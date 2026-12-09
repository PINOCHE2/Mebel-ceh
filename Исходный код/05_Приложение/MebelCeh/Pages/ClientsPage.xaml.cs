using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Dialogs;
using MebelCeh.Models;

namespace MebelCeh.Pages;

public partial class ClientsPage : UserControl
{
    private List<Client> _all = new();

    public ClientsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        try
        {
            using var db = new AppDbContext();
            _all = db.Clients.OrderBy(c => c.Name).ToList();
            ApplyFilter();
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void ApplyFilter()
    {
        var search = SearchBox.Text.Trim();
        var list = string.IsNullOrWhiteSpace(search)
            ? _all
            : _all.Where(c =>
                c.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                c.Phone.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (c.Email ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();

        ClientsGrid.ItemsSource = list;
        CountText.Text = $"Клиентов: {list.Count}";
    }

    private void Search_Changed(object sender, TextChangedEventArgs e) => ApplyFilter();

    private Client? Selected => ClientsGrid.SelectedItem as Client;

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var wnd = new ClientEditWindow(null) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите клиента.");
            return;
        }

        var wnd = new ClientEditWindow(Selected.ClientId) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите клиента.");
            return;
        }

        if (!Ui.Confirm($"Удалить клиента «{Selected.Name}»?"))
            return;

        try
        {
            using var db = new AppDbContext();
            var client = db.Clients.Find(Selected.ClientId);
            if (client is not null)
            {
                db.Clients.Remove(client);
                db.SaveChanges();
            }
            LoadData();
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void ClientsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selected is not null)
            Edit_Click(sender, e);
    }
}
