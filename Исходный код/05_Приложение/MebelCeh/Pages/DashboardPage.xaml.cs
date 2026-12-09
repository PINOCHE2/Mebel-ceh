using System.Windows.Controls;
using MebelCeh.Common;
using MebelCeh.Data;

namespace MebelCeh.Pages;

public partial class DashboardPage : UserControl
{
    public DashboardPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        try
        {
            using var db = new AppDbContext();

            ActiveOrdersText.Text = db.Orders
                .Count(o => o.Status != "completed" && o.Status != "cancelled")
                .ToString();

            ClientsText.Text = db.Clients.Count().ToString();
            ProductsText.Text = db.Products.Count().ToString();

            var debt = db.OrderSummaries.Sum(s => (decimal?)s.Debt) ?? 0m;
            DebtText.Text = Ui.Money(debt);

            RecentGrid.ItemsSource = db.OrderSummaries
                .OrderByDescending(s => s.CreatedAt)
                .Take(6)
                .ToList();

            LowStockGrid.ItemsSource = db.LowStocks
                .OrderBy(s => s.ShortageQty)
                .Take(6)
                .ToList();
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }
}
