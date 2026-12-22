
using System;
using MarcoPoloRestaurant.Data;

namespace MarcoPoloRestaurant.Services;

public class DashboardService
{
    private int GetValue(string query)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = query;

        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public int GetTotalOrders()
    {
        return GetValue(
            "SELECT COUNT(*) FROM Orders");
    }

    public int GetMenuItems()
    {
        return GetValue(
            "SELECT COUNT(*) FROM MenuItems WHERE IsAvailable = 1");
    }

    public int GetPendingOrders()
    {
        return GetValue(
            "SELECT COUNT(*) FROM Orders WHERE Status = 'Pending'");
    }

    public int GetTodaySales()
    {
        return GetValue(@"
            SELECT COALESCE(SUM(Bills.Amount), 0)
            FROM Bills
            INNER JOIN Orders
            ON Bills.OrderId = Orders.OrderId
            WHERE date(Orders.OrderDate) =
                  date('now', 'localtime')
        ");
    }
}
