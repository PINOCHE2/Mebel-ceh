using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Dialogs;
using MebelCeh.Models;
using MebelCeh.Services;

namespace MebelCeh.Pages;

public partial class UsersPage : UserControl
{
    private List<User> _all = new();

    public UsersPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        try
        {
            using var db = new AppDbContext();
            _all = db.Users.OrderBy(u => u.FullName).ToList();
            UsersGrid.ItemsSource = _all;
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private User? Selected => UsersGrid.SelectedItem as User;

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var wnd = new UserEditWindow(null) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите пользователя.");
            return;
        }

        var wnd = new UserEditWindow(Selected.UserId) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите пользователя.");
            return;
        }

        var wnd = new PasswordResetWindow(Selected.UserId, Selected.FullName) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            Ui.Info("Пароль изменён.");
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите пользователя.");
            return;
        }

        if (Selected.UserId == Session.CurrentUser?.UserId)
        {
            Ui.Error("Нельзя удалить пользователя, под которым вы работаете.");
            return;
        }

        if (!Ui.Confirm($"Удалить пользователя «{Selected.FullName}»?"))
            return;

        try
        {
            using var db = new AppDbContext();
            var user = db.Users.Find(Selected.UserId);
            if (user is not null)
            {
                db.Users.Remove(user);
                db.SaveChanges();
            }
            LoadData();
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void UsersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selected is not null)
            Edit_Click(sender, e);
    }
}
