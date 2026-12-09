using System.Globalization;
using System.Windows;
using MebelCeh.Common;
using MebelCeh.Data;

namespace MebelCeh.Dialogs;

public partial class MaterialEditWindow : Window
{
    private readonly int? _id;

    public MaterialEditWindow(int? materialId)
    {
        InitializeComponent();
        _id = materialId;
        Title = materialId is null ? "Новый материал" : "Редактирование материала";

        if (materialId is not null)
        {
            using var db = new AppDbContext();
            var m = db.Materials.Find(materialId.Value);
            if (m is not null)
            {
                NameBox.Text = m.Name;
                UnitBox.Text = m.Unit;
                PriceBox.Text = m.Price.ToString("0.##", CultureInfo.CurrentCulture);
                StockBox.Text = m.StockQty.ToString("0.###", CultureInfo.CurrentCulture);
                MinStockBox.Text = m.MinStock.ToString("0.###", CultureInfo.CurrentCulture);
            }

            StockBox.IsEnabled = false;
            StockHint.Visibility = Visibility.Visible;
        }

        Loaded += (_, _) => NameBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var unit = UnitBox.Text.Trim();

        if (name.Length == 0 || unit.Length == 0)
        {
            Ui.Error("Заполните название и единицу измерения.");
            return;
        }

        if (!TryDecimal(PriceBox.Text, out var price) || price < 0 ||
            !TryDecimal(MinStockBox.Text, out var minStock) || minStock < 0 ||
            !TryDecimal(StockBox.Text, out var stock) || stock < 0)
        {
            Ui.Error("Проверьте числовые значения.");
            return;
        }

        try
        {
            using var db = new AppDbContext();

            if (_id is null)
            {
                db.Materials.Add(new Models.Material
                {
                    Name = name,
                    Unit = unit,
                    Price = price,
                    StockQty = stock,
                    MinStock = minStock
                });
            }
            else
            {
                var m = db.Materials.Find(_id.Value);
                if (m is null)
                {
                    Ui.Error("Материал не найден.");
                    return;
                }

                m.Name = name;
                m.Unit = unit;
                m.Price = price;
                m.MinStock = minStock;
            }

            db.SaveChanges();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private static bool TryDecimal(string text, out decimal value)
        => decimal.TryParse(text.Trim(), NumberStyles.Number,
            CultureInfo.CurrentCulture, out value);

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
