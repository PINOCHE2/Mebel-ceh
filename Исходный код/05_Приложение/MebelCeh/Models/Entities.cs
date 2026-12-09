using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MebelCeh.Models;

// ============================================================
//  Сущности БД (соответствуют 04_БазаДанных/init/01_schema.sql)
// ============================================================

public class User
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "";   // admin / manager / master

    public string RoleName => Role switch
    {
        "admin"   => "Администратор",
        "manager" => "Менеджер",
        "master"  => "Мастер",
        _         => Role
    };

    public override string ToString() => FullName;
}

public class Client : INotifyPropertyChanged
{
    private string _name = "";
    private string _phone = "";
    private string? _email;
    private string? _address;

    public int ClientId { get; set; }
    public string Name
    {
        get => _name;
        set { _name = value; OnPropertyChanged(); }
    }
    public string Phone
    {
        get => _phone;
        set { _phone = value; OnPropertyChanged(); }
    }
    public string? Email
    {
        get => _email;
        set { _email = value; OnPropertyChanged(); }
    }
    public string? Address
    {
        get => _address;
        set { _address = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? p = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

    public override string ToString() => Name;
}

public class Product
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal BasePrice { get; set; }
    public decimal LaborHours { get; set; }

    public override string ToString() => Name;
}

public class Material
{
    public int MaterialId { get; set; }
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Price { get; set; }
    public decimal StockQty { get; set; }
    public decimal MinStock { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsLow => StockQty <= MinStock;

    public override string ToString() => Name;
}

public class ProductMaterial
{
    public int ProductId { get; set; }
    public int MaterialId { get; set; }
    public decimal QtyPerUnit { get; set; }
}

public class Order
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public int ClientId { get; set; }
    public int? MasterId { get; set; }
    public string Status { get; set; } = "new";
    public DateTime CreatedAt { get; set; }
    public DateOnly DueDate { get; set; }

    public Client? Client { get; set; }
    public User? Master { get; set; }
}

public class OrderItem
{
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal LineTotal => Quantity * UnitPrice;

    public Product? Product { get; set; }
}

public class Payment
{
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    public DateTime PaidAt { get; set; }
    public decimal Amount { get; set; }
}

public class MaterialMovement
{
    public long MovementId { get; set; }
    public int MaterialId { get; set; }
    public string MovementType { get; set; } = "in";   // in / out
    public decimal Quantity { get; set; }
    public DateTime MovedAt { get; set; }

    public Material? Material { get; set; }
}

public class OrderStatusHistory
{
    public long HistoryId { get; set; }
    public int OrderId { get; set; }
    public string Status { get; set; } = "";
    public DateTime ChangedAt { get; set; }
}

// ============================================================
//  Представления (read-only)
// ============================================================

public class OrderSummary
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string Status { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string? ClientPhone { get; set; }
    public string? MasterName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateOnly DueDate { get; set; }
    public int ItemsCount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Debt { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string StatusName => MebelCeh.Common.OrderStatuses.Name(Status);
}

public class LowStock
{
    public int MaterialId { get; set; }
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal StockQty { get; set; }
    public decimal MinStock { get; set; }
    public decimal ShortageQty { get; set; }
}

public class MasterWorkload
{
    public int MasterId { get; set; }
    public string FullName { get; set; } = "";
    public int ActiveOrders { get; set; }
    public int CompletedOrders { get; set; }
}

public class MonthlyRevenue
{
    public DateOnly Month { get; set; }
    public decimal Revenue { get; set; }
    public int PaidOrders { get; set; }
}
