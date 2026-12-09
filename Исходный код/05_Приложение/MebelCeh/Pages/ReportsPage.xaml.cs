using System.Windows;
using System.Windows.Controls;
using MebelCeh.Common;
using MebelCeh.Data;

namespace MebelCeh.Pages;

public partial class ReportsPage : UserControl
{
    public ReportsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        try
        {
            using var db = new AppDbContext();

            var revenue = db.MonthlyRevenues.OrderBy(r => r.Month).ToList();
            RevenueGrid.ItemsSource = revenue;
            RevenueTotal.Text = $"Итого выручка: {Ui.Money(revenue.Sum(r => r.Revenue))}";

            WorkloadGrid.ItemsSource = db.MasterWorkloads
                .OrderByDescending(w => w.ActiveOrders)
                .ThenBy(w => w.FullName)
                .ToList();

            var debts = db.OrderSummaries
                .Where(s => s.Debt > 0)
                .OrderByDescending(s => s.Debt)
                .ToList();
            DebtsGrid.ItemsSource = debts;
            DebtTotal.Text = $"Общий долг: {Ui.Money(debts.Sum(s => s.Debt))}";

            LowStockGrid.ItemsSource = db.LowStocks
                .OrderBy(s => s.ShortageQty)
                .ToList();
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadData();
}
