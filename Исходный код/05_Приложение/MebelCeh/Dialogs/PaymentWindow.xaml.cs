using System.Globalization;
using System.Windows;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Models;

namespace MebelCeh.Dialogs;

public partial class PaymentWindow : Window
{
    private readonly int _orderId;
    private readonly decimal _debt;

    public PaymentWindow(int orderId, decimal debt)
    {
        InitializeComponent();
        _orderId = orderId;
        _debt = debt;

        using var db = new AppDbContext();
        var order = db.OrderSummaries.FirstOrDefault(s => s.OrderId == orderId);
        TitleText.Text = order is null ? "Оплата заказа" : $"Оплата заказа {order.OrderNumber}";
        DebtText.Text = $"Сумма заказа: {Ui.Money(order?.TotalAmount ?? 0)}   •   долг: {Ui.Money(debt)}";

        AmountBox.Text = debt.ToString("0.00", CultureInfo.CurrentCulture);
        DateBox.SelectedDate = DateTime.Today;

        Loaded += (_, _) => AmountBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(AmountBox.Text.Trim(), NumberStyles.Number,
                CultureInfo.CurrentCulture, out var amount) || amount <= 0)
        {
            Ui.Error("Введите положительную сумму.");
            return;
        }

        if (amount > _debt)
        {
            Ui.Error($"Сумма больше долга ({Ui.Money(_debt)}).");
            return;
        }

        try
        {
            var date = DateBox.SelectedDate ?? DateTime.Today;
            var paidAt = DateTime.SpecifyKind(date.Date, DateTimeKind.Local).ToUniversalTime();

            using var db = new AppDbContext();
            db.Payments.Add(new Payment
            {
                OrderId = _orderId,
                Amount = amount,
                PaidAt = paidAt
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
