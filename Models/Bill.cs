
namespace MarcoPoloRestaurant.Models;

public class Bill
{
    public int BillId { get; set; }

    public int OrderId { get; set; }

    public string CustomerName { get; set; } = "";

    public int TableNumber { get; set; }

    public string OrderDate { get; set; } = "";

    public decimal Amount { get; set; }

    public string PaymentMethod { get; set; } = "Cash";

    public decimal ReceivedAmount { get; set; }

    public decimal Change =>
        ReceivedAmount - Amount;

    public string DisplayName =>
        $"Order #{OrderId} | Table {TableNumber} | {CustomerName}";
}
