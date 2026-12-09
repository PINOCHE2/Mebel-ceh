using System.Windows;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Services;

namespace MebelCeh.Dialogs;

public partial class PasswordResetWindow : Window
{
    private readonly int _userId;

    public PasswordResetWindow(int userId, string fullName)
    {
        InitializeComponent();
        _userId = userId;
        TitleText.Text = $"Смена пароля: {fullName}";
        Loaded += (_, _) => PasswordBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var password = PasswordBox.Password;
        var confirm = ConfirmBox.Password;

        if (password.Length < 5)
        {
            Ui.Error("Пароль должен быть не короче 5 символов.");
            return;
        }

        if (password != confirm)
        {
            Ui.Error("Пароли не совпадают.");
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var user = db.Users.Find(_userId);
            if (user is null)
            {
                Ui.Error("Пользователь не найден.");
                return;
            }

            user.PasswordHash = PasswordHasher.Hash(password);
            db.SaveChanges();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
