using System.Windows;
using System.Windows.Controls;
using MebelCeh.Pages;
using MebelCeh.Services;

namespace MebelCeh;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            UserNameText.Text = Session.DisplayName;
            UserRoleText.Text = Session.RoleName;
            TodayText.Text = DateTime.Now.ToString("dd.MM.yyyy");

            NavUsers.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            // По матрице прав мастер не видит справочники клиентов и изделий.
            NavClients.Visibility = Session.IsMaster ? Visibility.Collapsed : Visibility.Visible;
            NavProducts.Visibility = Session.IsMaster ? Visibility.Collapsed : Visibility.Visible;
            ShowPage("dashboard");
        };
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag })
            ShowPage(tag);
    }

    private void ShowPage(string tag)
    {
        PageTitle.Text = tag switch
        {
            "dashboard" => "Дашборд",
            "orders"    => "Заказы",
            "clients"   => "Клиенты",
            "products"  => "Изделия",
            "materials" => "Склад",
            "reports"   => "Отчёты",
            "users"     => "Пользователи",
            _           => "Мебельный цех"
        };

        ContentHost.Content = tag switch
        {
            "dashboard" => new DashboardPage(),
            "orders"    => new OrdersPage(),
            "clients"   => new ClientsPage(),
            "products"  => new ProductsPage(),
            "materials" => new MaterialsPage(),
            "reports"   => new ReportsPage(),
            "users"     => new UsersPage(),
            _           => new DashboardPage()
        };
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        Session.CurrentUser = null;
        new LoginWindow().Show();
        Close();
    }
}
