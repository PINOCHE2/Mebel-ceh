using System.Diagnostics;
using System.Text;

namespace MebelCeh.Launcher;

/// <summary>
/// Загрузчик «Мебельный цех». Делает запуск переносимым (флешка → другой ПК):
///  - при первом запуске инициализирует встроенный PostgreSQL;
///  - данные базы хранятся вне папки программы, поэтому обновление комплекта их не стирает;
///  - поднимает базу и запускает WPF-приложение;
///  - после закрытия приложения останавливает базу, чтобы данные с флешки
///    гарантированно записались в файлы.
/// </summary>
internal static class Program
{
    private static string Root => AppContext.BaseDirectory;
    private static bool _serverStartedByUs;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        var action = args.Length > 0 ? args[0].ToLowerInvariant() : "";

        try
        {
            return action switch
            {
                "--reset" => ResetDatabase(),
                "--stop" => StopDatabase(),
                _ => Run()
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine("ОШИБКА: " + ex.Message, ConsoleColor.Red);
            PauseIfInteractive();
            return 1;
        }
    }

    private static int Run()
    {
        if (IsImplementationRunning())
        {
            Console.WriteLine("Приложение уже запущено в другом окне.", ConsoleColor.Yellow);
            PauseIfInteractive();
            return 0;
        }

        Console.WriteLine();
        Console.WriteLine("================================================================");
        Console.WriteLine("  ИС «МЕБЕЛЬНЫЙ ЦЕХ»");
        Console.WriteLine("  Учёт заказов  •  встроенная база данных  •  без установки");
        Console.WriteLine("================================================================");
        Console.WriteLine();

        var data = EmbeddedDatabase.ClusterPath();
        var fresh = !File.Exists(Path.Combine(data, "PG_VERSION"));

        if (fresh)
            Console.WriteLine("Первый запуск базы. Это займёт 1–2 минуты, больше ждать не придётся.");

        Console.WriteLine("Запуск базы данных...");
        var alreadyRunning = EmbeddedDatabase.IsOurServerRunning(data);
        EmbeddedDatabase.EnsureRunning();
        _serverStartedByUs = !alreadyRunning;
        Console.WriteLine($"База данных готова: {EmbeddedDatabase.Host}:{EmbeddedDatabase.Port}", ConsoleColor.Green);
        Console.WriteLine();

        var process = LaunchImplementation();

        // Веб-просмотр БД — необязательный: если папки нет, просто пропускаем.
        var adminerPort = TryStartAdminer();
        if (adminerPort is not null)
            Console.WriteLine($"Просмотр базы (Adminer): http://localhost:{adminerPort}");

        Console.WriteLine("Приложение открыто.");
        Console.WriteLine("Это окно можно свернуть — база продолжит работу.");
        Console.WriteLine();

        process.WaitForExit();
        Console.WriteLine("Приложение закрыто.");

        if (_serverStartedByUs)
        {
            Console.WriteLine("Остановка базы данных...");
            EmbeddedDatabase.StopServer(EmbeddedDatabase.ClusterPath());
            Console.WriteLine("База остановлена, данные записаны.");
        }

        Console.WriteLine("Готово.");
        PauseIfInteractive();
        return 0;
    }

    private static Process LaunchImplementation()
    {
        var dir = Path.Combine(Root, "app");
        var exe = Path.Combine(dir, "MebelCeh.exe");
        if (!File.Exists(exe))
            throw new InvalidOperationException("Не найден файл приложения: " + exe);

        var psi = new ProcessStartInfo
        {
            FileName = exe,
            WorkingDirectory = dir,
            UseShellExecute = false,
        };
        psi.Environment[EmbeddedDatabase.ConnectionEnv] = EmbeddedDatabase.ConnectionString;
        psi.Environment["MEBEL_DB_DATA"] = EmbeddedDatabase.ClusterPath();

        return Process.Start(psi)
            ?? throw new InvalidOperationException("Не удалось запустить приложение.");
    }

    /// <summary>Запускает встроенный Adminer, если он есть в комплекте. Иначе null.</summary>
    private static int? TryStartAdminer()
    {
        var php = Path.Combine(Root, "php", "php.exe");
        var adminer = Path.Combine(Root, "Adminer", "adminer.php");
        if (!File.Exists(php) || !File.Exists(adminer))
            return null;

        try
        {
            var port = FindFreePort(8080);
            var psi = new ProcessStartInfo
            {
                FileName = php,
                Arguments = $"-S 127.0.0.1:{port} -t \"{Path.GetDirectoryName(adminer)}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(adminer)!
            };
            Process.Start(psi);
            return port;
        }
        catch
        {
            return null;
        }
    }

    private static int ResetDatabase()
    {
        Console.WriteLine("Сброс базы данных к демонстрационным данным...");
        if (IsImplementationRunning())
            throw new InvalidOperationException("Сначала закройте приложение.");

        EmbeddedDatabase.DropVolume();
        EmbeddedDatabase.EnsureRunning();
        EmbeddedDatabase.StopServer(EmbeddedDatabase.ClusterPath());
        Console.WriteLine("Готово.", ConsoleColor.Green);
        return 0;
    }

    private static int StopDatabase()
    {
        var data = EmbeddedDatabase.ClusterPath();
        if (EmbeddedDatabase.IsOurServerRunning(data))
            EmbeddedDatabase.StopServer(data);
        Console.WriteLine("База остановлена. Данные сохранены.");
        return 0;
    }

    private static bool IsImplementationRunning()
    {
        try
        {
            return Process.GetProcesses()
                .Any(p =>
                {
                    try
                    {
                        return string.Equals(p.ProcessName, "MebelCeh", StringComparison.OrdinalIgnoreCase)
                               && p.Id != Environment.ProcessId;
                    }
                    catch
                    {
                        return false;
                    }
                });
        }
        catch
        {
            return false;
        }
    }

    private static int FindFreePort(int from)
    {
        for (var port = from; port < from + 20; port++)
        {
            try
            {
                var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, port);
                listener.Start();
                listener.Stop();
                return port;
            }
            catch (System.Net.Sockets.SocketException) { }
        }
        throw new InvalidOperationException("Не удалось найти свободный локальный порт для Adminer.");
    }

    private static void PauseIfInteractive()
    {
        if (!Console.IsInputRedirected)
        {
            Console.WriteLine("Нажмите любую клавишу для выхода...");
            Console.ReadKey(true);
        }
    }
}
