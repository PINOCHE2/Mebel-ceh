using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MebelCeh.Common;
using MebelCeh.Data;
using MebelCeh.Models;
using MebelCeh.Services;
using Microsoft.EntityFrameworkCore;

namespace MebelCeh.Dialogs;

public partial class OrderEditWindow : Window
{
    private readonly int? _orderId;
    private readonly List<OrderItemRow> _removed = new();
    private readonly List<User> _masters;
    private readonly string _savedSnapshot = "";

    public ObservableCollection<OrderItemRow> Items { get; } = new();
    public List<Product> Products { get; } = new();

    public OrderEditWindow(int? orderId)
    {
        InitializeComponent();
        _orderId = orderId;
        Title = orderId is null ? "Новый заказ" : "Заказ";

        ItemsGrid.ItemsSource = Items;
        Items.CollectionChanged += (_, _) =>
        {
            UpdateTotal();
            MarkDirty();
        };

        using var db = new AppDbContext();
        Products.AddRange(db.Products.AsNoTracking().OrderBy(p => p.Name).ToList());
        ClientCombo.ItemsSource = db.Clients.AsNoTracking().OrderBy(c => c.Name).ToList();

        _masters = db.Users.AsNoTracking()
            .Where(u => u.Role == "master")
            .OrderBy(u => u.FullName)
            .ToList();

        var masterItems = new List<User?> { null };
        masterItems.AddRange(_masters);
        MasterCombo.ItemsSource = masterItems;

        StatusCombo.ItemsSource = OrderStatuses.All
            .Select(s => new StatusOption(s.Code, s.Name))
            .ToList();

        if (orderId is null)
        {
            NumberText.Text = GenerateNumber(db);
            StatusCombo.SelectedValue = "new";
            CreatedBox.SelectedDate = DateTime.Today;
            DueBox.SelectedDate = DateTime.Today.AddDays(14);
        }
        else
        {
            LoadOrder(db, orderId.Value);
        }

        UpdateTotal();

        // Снимок исходного состояния для подтверждения несохранённых изменений.
        _savedSnapshot = Snapshot();
        _dirty = false;
        foreach (var c in new[] { ClientCombo, MasterCombo, StatusCombo })
            c.SelectionChanged += (_, _) => MarkDirty();
        CreatedBox.SelectedDateChanged += (_, _) => MarkDirty();
        DueBox.SelectedDateChanged += (_, _) => MarkDirty();

        // Мастер может открыть карточку только для чтения — правка запрещена.
        ApplyRights();

        Loaded += (_, _) => ClientCombo.Focus();
        Closing += OnClosing;
    }

    /// <summary>Блокирует редактирование для роли «мастер» (п. SEC-01/02).</summary>
    private void ApplyRights()
    {
        if (!Session.IsMaster) return;

        ClientCombo.IsEnabled = false;
        MasterCombo.IsEnabled = false;
        StatusCombo.IsEnabled = false;
        CreatedBox.IsEnabled = false;
        DueBox.IsEnabled = false;
        ItemsGrid.IsReadOnly = true;
        AddItemButton.Visibility = Visibility.Collapsed;
        RemoveItemButton.Visibility = Visibility.Collapsed;
        SaveButton.Visibility = Visibility.Collapsed;
        MarkReadOnlyText.Text = $"Режим просмотра: {Session.DisplayName}. Изменение заказов доступно менеджеру.";
        MarkReadOnly.Visibility = Visibility.Visible;
    }

    private void LoadOrder(AppDbContext db, int orderId)
    {
        var order = db.Orders.AsNoTracking().FirstOrDefault(o => o.OrderId == orderId);
        if (order is null)
        {
            Ui.Error("Заказ не найден.");
            Close();
            return;
        }

        NumberText.Text = order.OrderNumber;
        ClientCombo.SelectedValue = order.ClientId;
        MasterCombo.SelectedValue = order.MasterId;
        StatusCombo.SelectedValue = order.Status;
        CreatedBox.SelectedDate = order.CreatedAt.ToLocalTime().Date;
        DueBox.SelectedDate = order.DueDate.ToDateTime(TimeOnly.MinValue);

        var rows = db.OrderItems.AsNoTracking()
            .Where(i => i.OrderId == orderId)
            .OrderBy(i => i.OrderItemId)
            .ToList();

        var productNames = Products.ToDictionary(p => p.ProductId, p => p.Name);

        foreach (var item in rows)
        {
            Items.Add(new OrderItemRow
            {
                OrderItemId = item.OrderItemId,
                ProductId = item.ProductId,
                ProductName = productNames.TryGetValue(item.ProductId, out var name) ? name : "",
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            });
        }

        // После загрузки считаем состояние «чистым».
        UpdateTotal();
    }

    private static string GenerateNumber(AppDbContext db)
    {
        var prefix = $"{DateTime.Today.Year}-";
        var numbers = db.Orders.AsNoTracking()
            .Where(o => o.OrderNumber.StartsWith(prefix))
            .Select(o => o.OrderNumber)
            .ToList();

        var last = numbers
            .Select(n => int.TryParse(n[prefix.Length..], out var v) ? v : 0)
            .DefaultIfEmpty(0)
            .Max();

        return prefix + (last + 1).ToString("D4");
    }

    private void UpdateTotal()
    {
        TotalText.Text = $"Итого: {Ui.Money(Items.Sum(i => i.LineTotal))}";
    }

    #region Подтверждение несохранённых изменений (п. FN-06, ERR-05)

    private bool _dirty;

    private string Snapshot()
    {
        var items = string.Join("|", Items.Select(i =>
            $"{i.ProductId}:{i.Quantity}:{i.UnitPrice}"));
        return string.Join("~",
            ClientCombo.SelectedValue?.ToString() ?? "",
            MasterCombo.SelectedValue?.ToString() ?? "",
            StatusCombo.SelectedValue?.ToString() ?? "",
            CreatedBox.SelectedDate?.ToString("yyyy-MM-dd") ?? "",
            DueBox.SelectedDate?.ToString("yyyy-MM-dd") ?? "",
            items);
    }

    private void MarkDirty()
    {
        _dirty = true;
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Если уже закрылись кнопкой «Сохранить», DialogResult = true — не спрашиваем.
        if (DialogResult == true || !_dirty)
            return;

        if (Snapshot() == _savedSnapshot)
            return;

        if (Session.IsMaster)
            return; // режим только для чтения — менять нечего

        if (Ui.Confirm("Есть несохранённые изменения. Закрыть без сохранения?", "Новый заказ") == false)
            e.Cancel = true;
    }

    #endregion

    private void AddItem_Click(object sender, RoutedEventArgs e)
    {
        var defaultProduct = Products.FirstOrDefault();
        if (defaultProduct is null)
        {
            Ui.Info("Сначала добавьте хотя бы одно изделие в справочник.");
            return;
        }

        var row = new OrderItemRow
        {
            ProductId = defaultProduct.ProductId,
            ProductName = defaultProduct.Name,
            UnitPrice = defaultProduct.BasePrice,
            Quantity = 1
        };

        Items.Add(row);
        ItemsGrid.SelectedItem = row;
        ItemsGrid.ScrollIntoView(row);
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (ItemsGrid.SelectedItem is not OrderItemRow row)
        {
            Ui.Info("Выберите позицию для удаления.");
            return;
        }

        if (row.OrderItemId > 0)
            _removed.Add(row);

        Items.Remove(row);
    }

    private void Product_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox { SelectedItem: Product product } combo)
            return;

        if (combo.DataContext is OrderItemRow row)
        {
            row.ProductName = product.Name;
            row.UnitPrice = product.BasePrice;
            MarkDirty();
            UpdateTotal();
        }
    }

    private void ItemsGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        MarkDirty();
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdateTotal));
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (Session.IsMaster)
        {
            Ui.Error("Мастер не может изменять заказы.");
            return;
        }

        if (ClientCombo.SelectedValue is not int clientId)
        {
            Ui.Error("Выберите клиента.");
            return;
        }

        if (DueBox.SelectedDate is null)
        {
            Ui.Error("Укажите срок выполнения.");
            return;
        }

        if (StatusCombo.SelectedValue is not string status || status.Length == 0)
        {
            Ui.Error("Выберите статус заказа.");
            return;
        }

        if (Items.Count == 0)
        {
            Ui.Error("Добавьте хотя бы одну позицию.");
            return;
        }

        if (Items.Any(i => i.ProductId <= 0 || i.Quantity <= 0 || i.UnitPrice < 0))
        {
            Ui.Error("Проверьте позиции: изделие, количество и цена должны быть заполнены.");
            return;
        }

        try
        {
            using var db = new AppDbContext();

            var dueDate = DateOnly.FromDateTime(DueBox.SelectedDate.Value.Date);
            var createdAt = ToUtc(CreatedBox.SelectedDate ?? DateTime.Today);

            if (dueDate < DateOnly.FromDateTime(createdAt.ToLocalTime()))
            {
                Ui.Error("Срок выполнения не может быть раньше даты создания.");
                return;
            }

            int? masterId = MasterCombo.SelectedValue as int?;

            if (_orderId is not null)
            {
                var previous = db.Orders.AsNoTracking()
                    .Where(o => o.OrderId == _orderId.Value)
                    .Select(o => o.Status)
                    .FirstOrDefault();

                if (previous is not null && previous != status &&
                    !OrderStatuses.CanMove(previous, status))
                {
                    Ui.Error($"Недопустимый переход статуса: «{OrderStatuses.Name(previous)}» → «{OrderStatuses.Name(status)}».");
                    return;
                }
            }

            Order order;

            // Вся работа по заказу выполняется в одной транзакции: или всё, или ничего.
            using var tx = db.Database.BeginTransaction();

            if (_orderId is null)
            {
                order = new Order
                {
                    OrderNumber = NumberText.Text,
                    ClientId = clientId,
                    MasterId = masterId,
                    Status = status,
                    CreatedAt = createdAt,
                    DueDate = dueDate
                };
                db.Orders.Add(order);
                db.SaveChanges();

                // Первая запись истории (смену статусов дальше пишет триггер БД).
                db.OrderStatusHistory.Add(new OrderStatusHistory
                {
                    OrderId = order.OrderId,
                    Status = order.Status,
                    ChangedAt = DateTime.UtcNow
                });

                foreach (var row in Items)
                {
                    db.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.OrderId,
                        ProductId = row.ProductId,
                        Quantity = row.Quantity,
                        UnitPrice = row.UnitPrice
                    });
                }
            }
            else
            {
                order = db.Orders.Find(_orderId.Value)
                        ?? throw new InvalidOperationException("Заказ не найден.");

                order.ClientId = clientId;
                order.MasterId = masterId;
                order.Status = status;
                order.CreatedAt = createdAt;
                order.DueDate = dueDate;

                foreach (var removed in _removed)
                {
                    var entity = db.OrderItems.Find(removed.OrderItemId);
                    if (entity is not null)
                        db.OrderItems.Remove(entity);
                }

                foreach (var row in Items)
                {
                    if (row.OrderItemId > 0)
                    {
                        var entity = db.OrderItems.Find(row.OrderItemId);
                        if (entity is not null)
                        {
                            entity.ProductId = row.ProductId;
                            entity.Quantity = row.Quantity;
                            entity.UnitPrice = row.UnitPrice;
                        }
                    }
                    else
                    {
                        db.OrderItems.Add(new OrderItem
                        {
                            OrderId = order.OrderId,
                            ProductId = row.ProductId,
                            Quantity = row.Quantity,
                            UnitPrice = row.UnitPrice
                        });
                    }
                }
            }

            db.SaveChanges();
            tx.Commit();

            _dirty = false;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Ui.Error(Ui.ErrorText(ex));
        }
    }

    private void Status_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Отслеживаем смену статуса для подтверждения несохранённых изменений.
        // Допустимость перехода проверяется в Save_Click.
        MarkDirty();
    }

    private static DateTime ToUtc(DateTime date)
    {
        var local = DateTime.SpecifyKind(date.Date, DateTimeKind.Local);
        return local.ToUniversalTime();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private sealed record StatusOption(string Code, string Name);
}
