using System.Globalization;
using System.Windows;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Models;

namespace MebelCeh.Dialogs;

public partial class MovementWindow : Window
{
    private readonly int _materialId;
    private readonly bool _incoming;
    private decimal _stock;

    public MovementWindow(int materialId, bool incoming)
    {
        InitializeComponent();
        _materialId = materialId;
        _incoming = incoming;

        Title = incoming ? "Приход материала" : "Расход материала";
        TitleText.Text = Title;

        using var db = new AppDbContext();
        var m = db.Materials.Find(materialId);
        if (m is not null)
        {
            _stock = m.StockQty;
            StockText.Text = $"Остаток: {m.StockQty:N3} {m.Unit}";
        }

        Loaded += (_, _) => QtyBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(QtyBox.Text.Trim(), NumberStyles.Number,
                CultureInfo.CurrentCulture, out var qty) || qty <= 0)
        {
            Ui.Error("Введите положительное количество.");
            return;
        }

        if (!_incoming && qty > _stock)
        {
            Ui.Error($"Недостаточно материала: остаток {_stock:N3}.");
            return;
        }

        try
        {
            using var db = new AppDbContext();
            db.MaterialMovements.Add(new MaterialMovement
            {
                MaterialId = _materialId,
                MovementType = _incoming ? "in" : "out",
                Quantity = qty,
                MovedAt = DateTime.UtcNow
            });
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
