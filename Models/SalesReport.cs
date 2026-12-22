
namespace MarcoPoloRestaurant.Models;

public class SalesReport
{
    public int TotalOrders { get; set; }

    public int CompletedOrders { get; set; }

    public int PendingOrders { get; set; }

    public decimal TotalRevenue { get; set; }

    public decimal CashSales { get; set; }

    public decimal CardSales { get; set; }

    public decimal AverageOrderValue =>
        CompletedOrders == 0
        ? 0
        : TotalRevenue / CompletedOrders;
}

public class FoodSales
{
    public string Name { get; set; } = "";

    public int Quantity { get; set; }

    public decimal Revenue { get; set; }
}
