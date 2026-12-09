using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using Npgsql;

namespace MebelCeh.Launcher;

/// <summary>
/// Встроенная база данных. PostgreSQL лежит в папке комплекта (pgsql\), а данные
/// кластера — во внешнем томе (%LocalAppData%\MebelCeh\dbdata\&lt;хэш пути&gt;).
/// Так обновление папки с программой не стирает заказы, а перенос папки на другой
/// компьютер с тем же путём подхватывает данные снова.
/// </summary>
internal static class EmbeddedDatabase
{
    public const string Host = "localhost";
    public const int Port = 5432;
    public const string Database = "mebel";
    public const string User = "mebel";
    public const string Password = "mebel_dev_2026";

    /// <summary>Переменная среды, через которую лаунчер передаёт строку подключения клиенту.</summary>
    public const string ConnectionEnv = "MEBEL_CONNECTION";

    public static string ConnectionString =>
        $"Host={Host};Port={Port};Database={Database};Username={User};Password={Password};Timeout=10";

    private static string Root => AppContext.BaseDirectory;

    // PostgreSQL не переносит не-ASCII (кириллицу) в путях. Поэтому, если папка
    // комплекта лежит в каталоге с русскими буквами, рантайм один раз копируется
    // в ASCII-папку профиля и запускается оттуда.
    private static bool RootIsAscii => Path.GetFullPath(Root).All(c => c < 128);

    private static string LocalAppData =>
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    private static string RuntimeRoot => Path.Combine(LocalAppData, "MebelCeh", "runtime");

    private static string PgHome =>
        RootIsAscii ? Path.Combine(Root, "pgsql") : Path.Combine(RuntimeRoot, "pgsql");

    private static string InitSql =>
        RootIsAscii ? Path.Combine(Root, "db-init") : Path.Combine(RuntimeRoot, "db-init");

    private static string Bin => Path.Combine(PgHome, "bin");

    /// <summary>Копирует рантайм (pgsql + db-init) в ASCII-папку, если комплект лежит в не-ASCII пути.</summary>
    private static void EnsureRuntimeAvailable()
    {
        if (RootIsAscii)
            return;

        if (File.Exists(Path.Combine(PgHome, "bin", "pg_ctl.exe")) &&
            Directory.Exists(InitSql))
            return;

        Console.WriteLine("Первый запуск: копирование базы в папку профиля (путь без русских букв)...", ConsoleColor.Cyan);

        var srcPg = Path.Combine(Root, "pgsql");
        if (!Directory.Exists(srcPg))
            throw new InvalidOperationException("Не найдена папка встроенной базы: " + srcPg);

        Directory.CreateDirectory(RuntimeRoot);
        CopyDirectory(srcPg, PgHome);

        var srcInit = Path.Combine(Root, "db-init");
        if (Directory.Exists(srcInit))
            CopyDirectory(srcInit, InitSql);
    }

    private static void CopyDirectory(string source, string destination)
    {
        if (Directory.Exists(destination))
        {
            try { Directory.Delete(destination, true); }
            catch { /* пересоздадим ниже */ }
        }

        Directory.CreateDirectory(destination);
        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            var target = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, true);
        }
    }

    public static string ClusterPath()
    {
        var full = Path.GetFullPath(Root).TrimEnd('\\').ToLowerInvariant();
        var bytes = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(full));
        var token = Convert.ToHexString(bytes)[..12];

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MebelCeh", "dbdata", token);
    }

    public static string LogPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MebelCeh", "server.log");

    public static string BinExe(string name) => Path.Combine(Bin, name + ".exe");

    /// <summary>Полный запуск: инициализация при первом обращении, старт сервера, ожидание готовности.</summary>
    public static void EnsureRunning()
    {
        EnsureRuntimeAvailable();

        if (!File.Exists(BinExe("pg_ctl")))
            throw new InvalidOperationException(
                "В комплекте не найден встроенный PostgreSQL.\n" +
                "Ожидаемая папка: " + PgHome);

        var data = ClusterPath();
        var initialized = File.Exists(Path.Combine(data, "PG_VERSION"));

        if (!initialized)
        {
            InitializeCluster(data);
        }

        var running = IsOurServerRunning(data);

        if (!running && !IsPortFree(Port))
            throw new InvalidOperationException(
                $"Порт {Port} занят другой программой (например, установленным PostgreSQL).\n" +
                "Остановите её и запустите приложение снова.");

        if (!running)
            StartServer(data);

        if (!WaitReady(30))
            throw new InvalidOperationException(
                $"База запущена, но не отвечает на порту {Port}.\n" +
                "Проверьте, что папка данных доступна: " + data + "\n" +
                "Логи: " + LogPath);
    }

    public static bool IsOurServerRunning(string data)
    {
        if (!File.Exists(BinExe("pg_ctl")))
            return false;

        try
        {
            var psi = new ProcessStartInfo(BinExe("pg_ctl"))
            {
                Arguments = $"status -D \"{data}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi)!;
            var outputTask = p.StandardOutput.ReadToEndAsync();
            p.StandardError.ReadToEnd();
            p.WaitForExit(8000);
            return p.ExitCode == 0 && outputTask.Result.Contains("PID");
        }
        catch
        {
            return false;
        }
    }

    public static void StopServer(string data)
    {
        try
        {
            // ВАЖНО: не перенаправляем stdout/stderr у pg_ctl stop — иначе на Windows
            // postgres может унаследовать пайпы и процесс зависнет. Вывод идёт в консоль.
            var psi = new ProcessStartInfo(BinExe("pg_ctl"))
            {
                Arguments = $"stop -D \"{data}\" -m fast -w -t 30",
                UseShellExecute = false,
                CreateNoWindow = false
            };
            using var p = Process.Start(psi)!;
            p.WaitForExit(35000);
        }
        catch { /* останавливать нечего */ }
    }

    private static void InitializeCluster(string data)
    {
        Console.WriteLine("Первая инициализация базы данных (1–2 минуты)...", ConsoleColor.Cyan);

        if (Directory.Exists(data))
        {
            try { Directory.Delete(data, true); }
            catch
            {
                throw new InvalidOperationException(
                    "Не удалось очистить папку данных базы — база ещё используется.\n" +
                    "Выйдите из приложения, дождитесь сообщения «База остановлена» и запустите снова.\n\n" +
                    "Путь: " + data);
            }
        }
        Directory.CreateDirectory(data);

        var pwFile = Path.Combine(Path.GetTempPath(), $"mebel_pw_{Guid.NewGuid():N}.tmp");
        File.WriteAllText(pwFile, Password);

        try
        {
            RunAndWait("initdb",
                $"-D \"{data}\" -U \"{User}\" --pwfile=\"{pwFile}\" " +
                "--auth-local=trust --auth-host=trust " +
                "--encoding=UTF8 --locale=C");
        }
        finally
        {
            try { File.Delete(pwFile); } catch { /* временный файл */ }
        }

        // Настройки только для этого кластера: порт, только localhost, объём под учебную базу.
        File.AppendAllText(Path.Combine(data, "postgresql.conf"),
            "\n# --- Мебельный цех: локальные настройки ---\n" +
            $"listen_addresses = '{Host}'\n" +
            $"port = {Port}\n" +
            "max_connections = 30\n" +
            "shared_buffers = 128MB\n");

        StartServer(data);

        try
        {
            ApplySchema();
        }
        catch
        {
            // Недоинициализированный кластер не должен «висеть» — гасим его перед выходом.
            StopServer(data);
            throw;
        }

        Console.WriteLine("База данных создана.", ConsoleColor.Green);
    }

    private static void ApplySchema()
    {
        RunSql("postgres", "CREATE DATABASE " + Database + ";");

        var files = Directory.GetFiles(InitSql, "*.sql", SearchOption.TopDirectoryOnly)
            .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (files.Count == 0)
            throw new InvalidOperationException("Не найдены SQL-скрипты для инициализации: " + InitSql);

        foreach (var file in files)
        {
            Console.WriteLine("  применяю " + Path.GetFileName(file) + "...");
            RunSql(Database, file);
        }
    }

    private static void RunAndWait(string exe, string args)
    {
        // Без перенаправления stdout/stderr: initdb запускает bootstrap-postgres,
        // который может унаследовать пайпы и не дать ReadToEnd() завершиться.
        var psi = new ProcessStartInfo(BinExe(exe))
        {
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = false
        };
        using var p = Process.Start(psi)!;
        p.WaitForExit();

        if (p.ExitCode != 0)
            throw new InvalidOperationException($"{exe} завершился с ошибкой (код {p.ExitCode}).");
    }

    /// <summary>Выполняет psql либо по файлу (-f), либо простой командой (-c).</summary>
    private static void RunSql(string database, string target)
    {
        var psi = new ProcessStartInfo(BinExe("psql"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        psi.ArgumentList.Add("-q");
        psi.ArgumentList.Add("-w");   // никогда не спрашивать пароль (авторизация trust)
        psi.ArgumentList.Add("-h");
        psi.ArgumentList.Add(Host);
        psi.ArgumentList.Add("-p");
        psi.ArgumentList.Add(Port.ToString());
        psi.ArgumentList.Add("-U");
        psi.ArgumentList.Add(User);
        psi.ArgumentList.Add("-d");
        psi.ArgumentList.Add(database);
        psi.ArgumentList.Add("-v");
        psi.ArgumentList.Add("ON_ERROR_STOP=1");

        if (File.Exists(target))
            psi.ArgumentList.Add("-f");
        else
            psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add(target);

        psi.Environment["PGPASSWORD"] = Password;
        psi.Environment["PGCLIENTENCODING"] = "UTF8";
        psi.Environment["PGCONNECT_TIMEOUT"] = "10";

        using var p = Process.Start(psi)!;
        var outTask = p.StandardOutput.ReadToEndAsync();
        var error = p.StandardError.ReadToEnd();
        p.WaitForExit();
        var output = outTask.Result;

        if (p.ExitCode != 0)
            throw new InvalidOperationException(
                $"Ошибка SQL ({Path.GetFileName(target)}):\n{error}\n{output}");
    }

    private static void StartServer(string data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);

        // ВАЖНО: не перенаправляем stdout/stderr у pg_ctl start. Сервер пишет лог в
        // LogPath через -l, а postgres не должен наследовать наши пайпы — иначе
        // ReadToEnd() никогда не завершится и запуск зависнет.
        var psi = new ProcessStartInfo(BinExe("pg_ctl"))
        {
            Arguments = $"start -D \"{data}\" -l \"{LogPath}\" -w -t 60",
            UseShellExecute = false,
            CreateNoWindow = false
        };
        using var p = Process.Start(psi)!;
        p.WaitForExit();

        if (p.ExitCode != 0)
            throw new InvalidOperationException(
                "Не удалось запустить PostgreSQL.\n\nЛоги: " + LogPath);
    }

    private static bool WaitReady(int seconds)
    {
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < deadline)
        {
            if (IsReady())
                return true;
            Thread.Sleep(300);
        }
        return false;
    }

    private static bool IsReady()
    {
        try
        {
            using var conn = new NpgsqlConnection(
                $"Host={Host};Port={Port};Database=postgres;Username={User};Password={Password};Timeout=2");
            conn.Open();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsPortFree(int port)
    {
        // Пытаемся занять порт сами: если получилось — он свободен, если SocketException — занят.
        // (Прежняя проверка через TcpClient.ConnectAsync().Wait(400) давала ложное «занято».)
        try
        {
            var listener = new TcpListener(System.Net.IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    /// <summary>Полное удаление тома данных (сброс базы к демонстрационной).</summary>
    public static void DropVolume()
    {
        var data = ClusterPath();
        if (!Directory.Exists(data))
            return;

        if (IsOurServerRunning(data))
            StopServer(data);

        // PostgreSQL на Windows освобождает файлы не сразу — пробуем несколько раз.
        for (var attempt = 0; attempt < 12; attempt++)
        {
            try
            {
                Directory.Delete(data, true);
                return;
            }
            catch (IOException) { Thread.Sleep(500); }
            catch (UnauthorizedAccessException) { Thread.Sleep(500); }
        }

        throw new InvalidOperationException("Не удалось удалить папку данных базы: " + data);
    }
}
