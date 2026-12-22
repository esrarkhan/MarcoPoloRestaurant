
namespace MarcoPoloRestaurant.Models;

public class OrderRecord
{
    public int OrderId { get; set; }

    public string CustomerName { get; set; } = "";

    public int TableNumber { get; set; }

    public string OrderDate { get; set; } = "";

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = "";

    public string PaymentMethod { get; set; } = "";

    public string Username { get; set; } = "";
}
