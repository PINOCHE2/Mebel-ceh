using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using Microsoft.Win32;
namespace MebelCeh.Common;

/// <summary>
/// Выгрузка списков в CSV. Экспорт — удобство для защиты (п. 6.7 архитектуры:
/// «экспорт в CSV/Excel — плюс»), данные при этом не меняются.
///
/// Важно: Excel в русской локали читает CSV с разделителем «;» и UTF-8 с BOM —
/// иначе кириллица превращается в «кракозябры», а числа с запятой ломаются.
/// </summary>
public static class Csv
{
    private const char Separator = ';';

    public static string Orders(IEnumerable<Models.OrderSummary> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Row("Номер", "Клиент", "Телефон", "Мастер", "Статус", "Создан", "Срок",
                          "Позиций", "Сумма", "Оплачено", "Долг"));

        foreach (var s in rows)
        {
            sb.AppendLine(Row(
                s.OrderNumber,
                s.ClientName,
                s.ClientPhone ?? "",
                s.MasterName ?? "",
                s.StatusName,
                s.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                s.DueDate.ToString("dd.MM.yyyy"),
                s.ItemsCount.ToString(CultureInfo.CurrentCulture),
                Money(s.TotalAmount),
                Money(s.PaidAmount),
                Money(s.Debt)));
        }

        return sb.ToString();
    }

    public static string Debts(IEnumerable<Models.OrderSummary> rows) => Orders(rows);

    public static string Revenue(IEnumerable<Models.MonthlyRevenue> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Row("Месяц", "Выручка", "Оплаченных заказов"));
        foreach (var r in rows)
            sb.AppendLine(Row(
                r.Month.ToString("MM.yyyy"),
                Money(r.Revenue),
                r.PaidOrders.ToString(CultureInfo.CurrentCulture)));
        return sb.ToString();
    }

    public static string Workload(IEnumerable<Models.MasterWorkload> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Row("Мастер", "Активные заказы", "Завершено"));
        foreach (var r in rows)
            sb.AppendLine(Row(
                r.FullName,
                r.ActiveOrders.ToString(CultureInfo.CurrentCulture),
                r.CompletedOrders.ToString(CultureInfo.CurrentCulture)));
        return sb.ToString();
    }

    public static string LowStock(IEnumerable<Models.LowStock> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Row("Материал", "Ед.", "Остаток", "Минимум", "Не хватает"));
        foreach (var r in rows)
            sb.AppendLine(Row(
                r.Name,
                r.Unit,
                r.StockQty.ToString("0.###", CultureInfo.CurrentCulture),
                r.MinStock.ToString("0.###", CultureInfo.CurrentCulture),
                r.ShortageQty.ToString("0.###", CultureInfo.CurrentCulture)));
        return sb.ToString();
    }

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.CurrentCulture);

    private static string Row(params string[] cells)
        => string.Join(Separator, cells.Select(Escape));

    private static string Escape(string? value)
    {
        value ??= "";
        if (value.IndexOfAny(new[] { Separator, '"', '\n', '\r' }) < 0)
            return value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>Сохранение текста в файл через стандартный диалог. Возвращает true, если сохранено.</summary>
    public static bool SaveWithDialog(Window? owner, string content, string title)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Экспорт: " + title,
            Filter = "CSV (Excel), *.csv",
            FileName = $"{title}_{DateTime.Now:yyyy-MM-dd_HH-mm}.csv",
            AddExtension = true,
            DefaultExt = ".csv",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(owner) != true)
            return false;

        try
        {
            File.WriteAllText(dialog.FileName, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            Ui.Info("Файл сохранён:\n" + dialog.FileName, "Экспорт");
            return true;
        }
        catch (Exception ex)
        {
            Ui.Error("Не удалось сохранить файл.\n\n" + ex.Message, "Экспорт");
            return false;
        }
    }
}
