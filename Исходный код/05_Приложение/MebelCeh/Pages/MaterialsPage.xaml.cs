using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Dialogs;
using MebelCeh.Models;

namespace MebelCeh.Pages;

public partial class MaterialsPage : UserControl
{
    private List<Material> _all = new();

    public MaterialsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadData();
    }

    private void LoadData()
    {
        try
        {
            using var db = new AppDbContext();
            _all = db.Materials.OrderBy(m => m.Name).ToList();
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
            : _all.Where(m => m.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();

        MaterialsGrid.ItemsSource = list;
        var low = list.Count(m => m.IsLow);
        CountText.Text = low > 0
            ? $"Материалов: {list.Count}, ниже минимума: {low}"
            : $"Материалов: {list.Count}";
    }

    private void Search_Changed(object sender, TextChangedEventArgs e) => ApplyFilter();

    private Material? Selected => MaterialsGrid.SelectedItem as Material;

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var wnd = new MaterialEditWindow(null) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите материал.");
            return;
        }

        var wnd = new MaterialEditWindow(Selected.MaterialId) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void In_Click(object sender, RoutedEventArgs e) => Move(true);

    private void Out_Click(object sender, RoutedEventArgs e) => Move(false);

    private void Move(bool incoming)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите материал.");
            return;
        }

        var wnd = new MovementWindow(Selected.MaterialId, incoming) { Owner = Window.GetWindow(this) };
        if (wnd.ShowDialog() == true)
            LoadData();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null)
        {
            Ui.Info("Выберите материал.");
            return;
        }

        if (!Ui.Confirm($"Удалить материал «{Selected.Name}»?"))
            return;

        try
        {
            using var db = new AppDbContext();
            var material = db.Materials.Find(Selected.MaterialId);
            if (material is not null)
            {
                db.Materials.Remove(material);
                db.SaveChanges();
            }
            LoadData();
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void MaterialsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selected is not null)
            Edit_Click(sender, e);
    }
}
