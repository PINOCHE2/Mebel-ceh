using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MebelCeh.Models;

/// <summary>Строка позиции заказа для редактирования в таблице.</summary>
public class OrderItemRow : INotifyPropertyChanged
{
    private int _productId;
    private string _productName = "";
    private int _quantity = 1;
    private decimal _unitPrice;

    public int OrderItemId { get; set; }

    public int ProductId
    {
        get => _productId;
        set { _productId = value; OnPropertyChanged(); }
    }

    public string ProductName
    {
        get => _productName;
        set { _productName = value; OnPropertyChanged(); }
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            _quantity = value < 1 ? 1 : value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LineTotal));
        }
    }

    public decimal UnitPrice
    {
        get => _unitPrice;
        set
        {
            _unitPrice = value < 0 ? 0 : value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LineTotal));
        }
    }

    public decimal LineTotal => Quantity * UnitPrice;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
