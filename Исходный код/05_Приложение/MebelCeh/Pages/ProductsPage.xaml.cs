using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Dialogs;
using MebelCeh.Models;

namespace MebelCeh.Pages;

public partial class ProductsPage : UserControl
{
    private List<Product> _all = new();

    public ProductsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        try
        {
            using var db = new AppDbContext();
            _all = db.Products.OrderBy(p => p.Name).ToList();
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
            : _all.Where(p =>
                p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();

        ProductsGrid.ItemsSource = list;
        CountText.Text = $"Изделий: {list.Count}";
    }

    private void Search_Changed(object sender, TextChangedEventArgs e) => ApplyFilter();

    private Product? Selected => ProductsGrid.SelectedItem as Product;

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var wnd = new ProductEditWindow(null) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите изделие.");
            return;
        }

        var wnd = new ProductEditWindow(Selected.ProductId) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите изделие.");
            return;
        }

        if (!Ui.Confirm($"Удалить изделие «{Selected.Name}»?"))
            return;

        try
        {
            using var db = new AppDbContext();
            var product = db.Products.Find(Selected.ProductId);
            if (product is not null)
            {
                db.Products.Remove(product);
                db.SaveChanges();
            }
            LoadData();
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void ProductsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selected is not null)
            Edit_Click(sender, e);
    }
}
