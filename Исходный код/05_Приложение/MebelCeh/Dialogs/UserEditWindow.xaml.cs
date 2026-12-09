using System.Windows;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Models;
using MebelCeh.Services;

namespace MebelCeh.Dialogs;

public partial class UserEditWindow : Window
{
    private readonly int? _id;

    public UserEditWindow(int? userId)
    {
        InitializeComponent();
        _id = userId;
        Title = userId is null ? "Новый пользователь" : "Редактирование пользователя";

        RoleCombo.ItemsSource = new List<RoleOption>
        {
            new("admin", "Администратор"),
            new("manager", "Менеджер"),
            new("master", "Мастер")
        };

        if (userId is null)
        {
            RoleCombo.SelectedValue = "master";
        }
        else
        {
            PasswordLabel.Text = "Новый пароль (если нужно сменить)";

            using var db = new AppDbContext();
            var user = db.Users.Find(userId.Value);
            if (user is not null)
            {
                NameBox.Text = user.FullName;
                LoginBox.Text = user.Login;
                RoleCombo.SelectedValue = user.Role;
            }
        }

        Loaded += (_, _) => NameBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var fullName = NameBox.Text.Trim();
        var login = LoginBox.Text.Trim();
        var role = RoleCombo.SelectedValue as string;
        var password = PasswordBox.Password;

        if (fullName.Length == 0 || login.Length == 0 || string.IsNullOrEmpty(role))
        {
            Ui.Error("Заполните ФИО, логин и роль.");
            return;
        }

        if (_id is null && password.Length < 5)
        {
            Ui.Error("Пароль должен быть не короче 5 символов.");
            return;
        }

        if (password.Length > 0 && password.Length < 5)
        {
            Ui.Error("Пароль должен быть не короче 5 символов.");
            return;
        }

        try
        {
            using var db = new AppDbContext();

            if (_id is null)
            {
                db.Users.Add(new User
                {
                    FullName = fullName,
                    Login = login,
                    Role = role!,
                    PasswordHash = PasswordHasher.Hash(password)
                });
            }
            else
            {
                var user = db.Users.Find(_id.Value);
                if (user is null)
                {
                    Ui.Error("Пользователь не найден.");
                    return;
                }

                user.FullName = fullName;
                user.Login = login;
                user.Role = role!;

                if (password.Length > 0)
                    user.PasswordHash = PasswordHasher.Hash(password);
            }

            db.SaveChanges();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private sealed record RoleOption(string Code, string Name);
}
