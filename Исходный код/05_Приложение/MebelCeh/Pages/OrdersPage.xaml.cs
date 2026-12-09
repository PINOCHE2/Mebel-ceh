using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Models;
using MebelCeh.Services;

namespace MebelCeh.Pages;

public partial class OrdersPage : UserControl
{
    private List<OrderSummary> _all = new();
    private bool _loading;

    public OrdersPage()
    {
        InitializeComponent();

        StatusCombo.Items.Add("Все статусы");
        foreach (var s in OrderStatuses.All)
            StatusCombo.Items.Add(s.Name);
        StatusCombo.SelectedIndex = 0;

        CreatedFromBox.DisplayDateEnd = DateTime.Today;
        CreatedToBox.DisplayDateEnd = DateTime.Today;

        // Права: мастеру показываем только свои заказы и не даём создавать/оплачивать.
        NewButton.Visibility = Session.IsManager ? Visibility.Visible : Visibility.Collapsed;
        PayButton.Visibility = Session.IsManager ? Visibility.Visible : Visibility.Collapsed;

        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        try
        {
            _loading = true;

            using var db = new AppDbContext();

            var query = db.OrderSummaries.AsNoTracking().AsQueryable();
            if (Session.IsMaster && Session.CurrentUser is { } me)
                query = query.Where(s => s.MasterName == me.FullName);

            _all = query.OrderByDescending(s => s.CreatedAt).ToList();
            ApplyFilter();
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
        finally
        {
            _loading = false;
        }
    }

    private void ApplyFilter()
    {
        var search = SearchBox.Text.Trim();
        var status = StatusCombo.SelectedIndex <= 0
            ? null
            : OrderStatuses.All[StatusCombo.SelectedIndex - 1].Code;

        IEnumerable<OrderSummary> query = _all;

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s =>
                s.OrderNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                s.ClientName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (s.ClientPhone ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (s.MasterName ?? "").Contains(search, StringComparison.OrdinalIgnoreCase));

        if (status is not null)
            query = query.Where(s => s.Status == status);

        if (CreatedFromBox.SelectedDate is { } from)
            query = query.Where(s => s.CreatedAt.Date >= from.Date);

        if (CreatedToBox.SelectedDate is { } to)
            query = query.Where(s => s.CreatedAt.Date <= to.Date);

        var list = query.ToList();
        OrdersGrid.ItemsSource = list;
        CountText.Text = $"Заказов: {list.Count}";
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading) ApplyFilter();
    }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;
        SearchBox.Text = "";
        StatusCombo.SelectedIndex = 0;
        CreatedFromBox.SelectedDate = null;
        CreatedToBox.SelectedDate = null;
        _loading = false;
        ApplyFilter();
    }

    private OrderSummary? Selected => OrdersGrid.SelectedItem as OrderSummary;

    private void New_Click(object sender, RoutedEventArgs e)
    {
        if (!Session.IsManager)
        {
            Ui.Error("Создавать заказы может только менеджер или администратор.");
            return;
        }

        var wnd = new Dialogs.OrderEditWindow(null) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите заказ в списке.");
            return;
        }

        var wnd = new Dialogs.OrderEditWindow(Selected.OrderId) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Pay_Click(object sender, RoutedEventArgs e)
    {
        if (!Session.IsManager)
        {
            Ui.Error("Вносить оплату может только менеджер или администратор.");
            return;
        }

        if (Selected is null)
        {
            Ui.Info("Выберите заказ в списке.");
            return;
        }

        if (Selected.Debt <= 0)
        {
            Ui.Info("Заказ уже полностью оплачен.");
            return;
        }

        var wnd = new Dialogs.PaymentWindow(Selected.OrderId, Selected.Debt) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void OrdersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selected is not null)
            Edit_Click(sender, e);
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var rows = OrdersGrid.ItemsSource as IEnumerable<OrderSummary>;
        if (rows is null) return;

        var csv = Csv.Orders(rows);
        Csv.SaveWithDialog(Window.GetWindow(this), csv, "Заказы");    }
}
