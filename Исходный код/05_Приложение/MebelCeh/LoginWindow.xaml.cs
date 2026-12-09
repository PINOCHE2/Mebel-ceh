using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Services;

namespace MebelCeh;

public partial class LoginWindow : Window
{
    private bool _busy;

    public LoginWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => LoginBox.Focus();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;

        ErrorText.Visibility = Visibility.Collapsed;

        var login = LoginBox.Text.Trim();
        var password = PasswordBox.Password;

        if (login.Length == 0 || password.Length == 0)
        {
            ShowError("Введите логин и пароль.");
            return;
        }

        _busy = true;
        LoginButton.IsEnabled = false;

        // Не блокируем UI-поток: проверка идёт к базе по сети (или к Docker).
        var progress = new WaitState(this, "Проверка...");

        try
        {
            var user = await Task.Run(() =>
            {
                if (!PasswordHasher.Verify(login, password))
                    return null;

                using var db = new AppDbContext();
                return db.Users.FirstOrDefault(u => u.Login == login);
            });

            if (user is null)
            {
                ShowError("Неверный логин или пароль.");
                return;
            }

            Session.CurrentUser = user;
            var main = new MainWindow();
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }
        catch (Exception ex)
        {
            var text = Ui.ErrorText(ex);
            if (!text.Contains("Нет связи", StringComparison.Ordinal))
                text += "\n\nПроверьте, что база запущена (меню «База данных» в трее или кнопка\n" +
                        "«Настройки подключения»).";
            ShowError(text);
        }
        finally
        {
            progress.Dispose();
            LoginButton.IsEnabled = true;
            _busy = false;
        }
    }

    private void Connection_Click(object sender, RoutedEventArgs e)
    {
        var wnd = new ConnectionWindow { Owner = this };
        wnd.ShowDialog();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        ErrorText.Foreground = (Brush)FindResource("Danger");
    }

    /// <summary>Временная смена курсора и текста кнопки на время ожидания.</summary>
    private sealed class WaitState : IDisposable
    {
        private readonly LoginWindow _owner;
        private readonly string _oldLabel;
        private readonly Cursor _oldCursor;

        public WaitState(LoginWindow owner, string label)
        {
            _owner = owner;
            _oldLabel = owner.LoginButton.Content as string ?? "Войти";
            _oldCursor = Mouse.OverrideCursor;

            owner.LoginButton.Content = label;
            Mouse.OverrideCursor = Cursors.Wait;
        }

        public void Dispose()
        {
            Mouse.OverrideCursor = _oldCursor;
            _owner.LoginButton.Content = _oldLabel;
        }
    }
}
