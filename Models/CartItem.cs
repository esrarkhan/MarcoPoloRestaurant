
using System.ComponentModel;

namespace MarcoPoloRestaurant.Models;

public class CartItem : INotifyPropertyChanged
{
    public int ItemId { get; set; }

    public string Name { get; set; } = "";

    public int Price { get; set; }

    private int quantity = 1;

    public int Quantity
    {
        get => quantity;

        set
        {
            quantity = value;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(Quantity)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(SubTotal)));
        }
    }

    // Automatically calculate item total
    public decimal SubTotal => (decimal)Price * Quantity;

    public event PropertyChangedEventHandler? PropertyChanged;
}
