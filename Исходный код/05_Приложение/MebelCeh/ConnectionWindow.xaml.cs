using System.Windows;
using MebelCeh.Data;
using Npgsql;

namespace MebelCeh;

public partial class ConnectionWindow : Window
{
    private bool _busy;

    public ConnectionWindow()
    {
        InitializeComponent();
        ConnectionBox.Text = DbSettings.ConnectionString;
    }

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;

        ShowStatus("Проверка подключения...", "MutedBrush");

        try
        {
            var connectionString = ConnectionBox.Text.Trim();
            var (users, tables) = await Task.Run(() =>
            {
                using var conn = new NpgsqlConnection(connectionString);
                conn.Open();

                using var cmdUsers = new NpgsqlCommand("SELECT count(*) FROM users", conn);
                var u = Convert.ToInt64(cmdUsers.ExecuteScalar());

                using var cmdTables = new NpgsqlCommand(
                    "SELECT count(*) FROM information_schema.tables " +
                    "WHERE table_schema = 'public' AND table_type = 'BASE TABLE'", conn);
                var t = Convert.ToInt64(cmdTables.ExecuteScalar());

                return (u, t);
            });

            ShowStatus($"Подключение успешно. Пользователей: {users}, таблиц: {tables}.", "Success");
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            ShowStatus("База доступна, но не инициализирована (нет таблицы users).\n" +
                       "Запустите базу повторно через «Запустить.cmd» или выполните init-скрипты.", "Danger");
        }
        catch (Exception ex)
        {
            var msg = ex switch
            {
                PostgresException pg => $"Ошибка базы ({pg.SqlState}): {pg.MessageText}",
                NpgsqlException => "Нет связи с базой данных. Проверьте, что PostgreSQL запущен.",
                _ => ex.Message
            };
            ShowStatus(msg, "Danger");
        }
        finally
        {
            _busy = false;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var connectionString = ConnectionBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Common.Ui.Error("Строка подключения пустая.");
            return;
        }

        try
        {
            // Проверяем синтаксис строки до сохранения — иначе приложение
            // стартует с «битой» настройкой и вход падает с неясной ошибкой.
            _ = new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch
        {
            Common.Ui.Error("Строка подключения задана неверно.\n\n" +
                            "Пример:\nHost=localhost;Port=5432;Database=mebel;Username=mebel;Password=mebel_dev_2026");
            return;
        }

        DbSettings.Save(connectionString, force: true);
        Common.Ui.Info("Строка подключения сохранена.");
        DialogResult = true;
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        ConnectionBox.Text = DbSettings.DefaultConnection;
        ShowStatus("Указаны стандартные параметры. Нажмите «Сохранить», чтобы применить.", "MutedBrush");
    }

    private void ShowStatus(string message, string brushKey)
    {
        StatusText.Foreground = (System.Windows.Media.Brush)FindResource(brushKey);
        StatusText.Text = message;
        StatusText.Visibility = Visibility.Visible;
    }
}
