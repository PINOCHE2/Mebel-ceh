using System.Globalization;
using System.Windows;
using MebelCeh.Common;
using MebelCeh.Data;

namespace MebelCeh.Dialogs;

public partial class ProductEditWindow : Window
{
    private readonly int? _id;

    public ProductEditWindow(int? productId)
    {
        InitializeComponent();
        _id = productId;
        Title = productId is null ? "Новое изделие" : "Редактирование изделия";

        if (productId is not null)
        {
            using var db = new AppDbContext();
            var p = db.Products.Find(productId.Value);
            if (p is not null)
            {
                NameBox.Text = p.Name;
                CategoryBox.Text = p.Category;
                PriceBox.Text = p.BasePrice.ToString("0.##", CultureInfo.CurrentCulture);
                HoursBox.Text = p.LaborHours.ToString("0.##", CultureInfo.CurrentCulture);
            }
        }

        Loaded += (_, _) => NameBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var category = CategoryBox.Text.Trim();

        if (name.Length == 0 || category.Length == 0)
        {
            Ui.Error("Заполните название и категорию.");
            return;
        }

        if (!decimal.TryParse(PriceBox.Text.Trim(), NumberStyles.Number,
                CultureInfo.CurrentCulture, out var price) || price < 0)
        {
            Ui.Error("Некорректная цена.");
            return;
        }

        if (!decimal.TryParse(HoursBox.Text.Trim(), NumberStyles.Number,
                CultureInfo.CurrentCulture, out var hours) || hours < 0)
        {
            Ui.Error("Некорректная трудоёмкость.");
            return;
        }

        try
        {
            using var db = new AppDbContext();

            if (_id is null)
            {
                db.Products.Add(new Models.Product
                {
                    Name = name,
                    Category = category,
                    BasePrice = price,
                    LaborHours = hours
                });
            }
            else
            {
                var p = db.Products.Find(_id.Value);
                if (p is null)
                {
                    Ui.Error("Изделие не найдено.");
                    return;
                }

                p.Name = name;
                p.Category = category;
                p.BasePrice = price;
                p.LaborHours = hours;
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
}
