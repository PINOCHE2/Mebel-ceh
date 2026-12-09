using System.IO;

namespace MebelCeh.Data;

/// <summary>
/// Настройки подключения с понятным порядком приоритета:
/// 1) переменная среды MEBEL_CONNECTION (используется лаунчером из комплекта);
/// 2) файл %AppData%\MebelCeh\connection.txt (ручная настройка пользователем);
/// 3) стандартные параметры из комплекта (локальная база в Docker).
/// </summary>
public static class DbSettings
{
    public const string DefaultConnection =
        "Host=localhost;Port=5432;Database=mebel;Username=mebel;Password=mebel_dev_2026;Timeout=5";

    public const string EnvVariable = "MEBEL_CONNECTION";

    private static readonly string ConfigDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MebelCeh");
    private static readonly string ConfigFile = Path.Combine(ConfigDir, "connection.txt");

    private static string? _connectionString;

    public static string ConnectionString
    {
        get
        {
            if (_connectionString is null)
                Load();
            return _connectionString!;
        }
        set => _connectionString = value;
    }

    public static string ConfigPath => ConfigFile;

    public static void Load()
    {
        var env = Sanitize(Environment.GetEnvironmentVariable(EnvVariable));
        if (env is not null)
        {
            _connectionString = env;
            return;
        }

        try
        {
            if (File.Exists(ConfigFile))
            {
                var text = Sanitize(File.ReadAllText(ConfigFile));
                if (text is not null)
                {
                    _connectionString = text;
                    return;
                }
            }
        }
        catch
        {
            // если файл недоступен — используем настройки по умолчанию
        }

        _connectionString = DefaultConnection;
    }

    /// <summary>
    /// Убирает BOM и переводы строк. Если в файле оказалось что-то не похожее
    /// на строку подключения (например, случайно введённый текст), возвращает null.
    /// </summary>
    private static string? Sanitize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var text = value.Trim().TrimStart('\uFEFF').Trim();
        return text.Contains('=') ? text : null;
    }

    /// <summary>
    /// Сохраняет строку подключения в файл пользователя.
    /// Если задана переменная среды (запуск из комплекта), она имеет приоритет,
    /// поэтому без force файл не перезаписывается — иначе пользователь думает,
    /// что настройка применилась, а приложение продолжает подключаться по-старому.
    /// </summary>
    public static void Save(string connectionString, bool force = false)
    {
        connectionString = connectionString.Trim();

        if (!force && Environment.GetEnvironmentVariable(EnvVariable) is not null)
            return;

        _connectionString = connectionString;
        Directory.CreateDirectory(ConfigDir);
        File.WriteAllText(ConfigFile, connectionString);
    }

    /// <summary>Удаляет пользовательскую настройку — снова используется значение по умолчанию.</summary>
    public static void ResetToDefault()
    {
        _connectionString = null;
        try
        {
            if (File.Exists(ConfigFile))
                File.Delete(ConfigFile);
        }
        catch
        {
            // не критично: останется прежнее значение
        }
    }

    /// <summary>Актуально ли текущее подключение, чтобы подсказать пользователю.</summary>
    public static bool HasUserOverride => Environment.GetEnvironmentVariable(EnvVariable) is null && File.Exists(ConfigFile);
}
