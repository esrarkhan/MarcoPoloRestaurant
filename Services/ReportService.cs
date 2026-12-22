
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using MarcoPoloRestaurant.Data;
using MarcoPoloRestaurant.Models;

namespace MarcoPoloRestaurant.Services;

public class ReportService
{
    // Retrieve all previous orders
    public List<OrderRecord> GetOrderHistory()
    {
        var orders = new List<OrderRecord>();

        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            SELECT
                Orders.OrderId,
                Orders.CustomerName,
                Orders.TableNumber,
                Orders.OrderDate,
                Orders.TotalAmount,
                Orders.Status,
                COALESCE(Bills.PaymentMethod, 'Unpaid'),
                Users.Username
            FROM Orders
            INNER JOIN Users
                ON Orders.UserId = Users.UserId
            LEFT JOIN Bills
                ON Orders.OrderId = Bills.OrderId
            ORDER BY Orders.OrderId DESC;
        ";

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            orders.Add(new OrderRecord
            {
                OrderId = reader.GetInt32(0),
                CustomerName = reader.GetString(1),
                TableNumber = reader.GetInt32(2),
                OrderDate = reader.GetString(3),
                TotalAmount = reader.GetInt64(4),
                Status = reader.GetString(5),
                PaymentMethod = reader.GetString(6),
                Username = reader.GetString(7)
            });
        }

        return orders;
    }

    // Filter orders by date using LINQ
    public List<OrderRecord> GetOrdersByDate(
        DateTime start, DateTime end)
    {
        return GetOrderHistory()
            .Where(order =>
            {
                bool valid = DateTime.TryParseExact(
                    order.OrderDate,
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime date);

                return valid &&
                       date.Date >= start.Date &&
                       date.Date <= end.Date;
            })
            .ToList();
    }

    // Calculate sales statistics using LINQ
    public SalesReport GetSalesReport(
        DateTime start, DateTime end)
    {
        var orders = GetOrdersByDate(start, end);

        var completed = orders
            .Where(o => o.Status == "Completed"
                     && o.PaymentMethod != "Unpaid")
            .ToList();

        return new SalesReport
        {
            TotalOrders = orders.Count,

            CompletedOrders = completed.Count,

            PendingOrders = orders.Count(
                o => o.Status == "Pending"),

            TotalRevenue = completed.Sum(
                o => o.TotalAmount),

            CashSales = completed
                .Where(o => o.PaymentMethod == "Cash")
                .Sum(o => o.TotalAmount),

            CardSales = completed
                .Where(o => o.PaymentMethod == "Card")
                .Sum(o => o.TotalAmount)
        };
    }

    // Find best-selling food items
    public List<FoodSales> GetBestSellingItems(
        DateTime start, DateTime end)
    {
        var items = new List<FoodSales>();

        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            SELECT
                MenuItems.Name,
                SUM(OrderLines.Quantity),
                SUM(OrderLines.Quantity *
                    OrderLines.UnitPrice)
            FROM OrderLines
            INNER JOIN MenuItems
                ON OrderLines.ItemId = MenuItems.ItemId
            INNER JOIN Orders
                ON OrderLines.OrderId = Orders.OrderId
            INNER JOIN Bills
                ON Orders.OrderId = Bills.OrderId
            WHERE Orders.Status = 'Completed'
              AND date(Orders.OrderDate)
                  BETWEEN $start AND $end
            GROUP BY MenuItems.ItemId, MenuItems.Name
            ORDER BY SUM(OrderLines.Quantity) DESC;
        ";

        cmd.Parameters.AddWithValue(
            "$start", start.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture));

        cmd.Parameters.AddWithValue(
            "$end", end.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture));

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            items.Add(new FoodSales
            {
                Name = reader.GetString(0),
                Quantity = reader.GetInt32(1),
                Revenue = reader.GetInt64(2)
            });
        }

        return items;
    }

    // Escape text for CSV files
    private string EscapeCsv(string value)
    {
        // Prevent spreadsheet formula interpretation
        if (value.Length > 0 &&
            "=+-@\t\r\n".Contains(value[0]))
        {
            value = "'" + value;
        }

        return "\"" +
            value.Replace("\"", "\"\"") + "\"";
    }

    // Export completed sales to CSV
    public string ExportReport(
        DateTime start, DateTime end)
    {
        var orders = GetOrdersByDate(start, end)
            .Where(o => o.Status == "Completed"
                     && o.PaymentMethod != "Unpaid")
            .ToList();

        var csv = new StringBuilder();

        csv.AppendLine(
            "Order ID,Customer,Table,Date," +
            "Amount,Status,Payment Method");

        foreach (var order in orders)
        {
            csv.AppendLine(
                $"{order.OrderId}," +
                $"{EscapeCsv(order.CustomerName)}," +
                $"{order.TableNumber}," +
                $"{EscapeCsv(order.OrderDate)}," +
                $"{order.TotalAmount.ToString(
                    CultureInfo.InvariantCulture)}," +
                $"{EscapeCsv(order.Status)}," +
                $"{EscapeCsv(order.PaymentMethod)}");
        }

        string folder = Path.Combine(
            Path.GetDirectoryName(Database.DbPath)!,
            "Reports");

        Directory.CreateDirectory(folder);

        string path = Path.Combine(
            folder,
            $"Sales_{DateTime.Now:yyyyMMdd_HHmmss_fff}.csv");

        File.WriteAllText(path, csv.ToString());

        return path;
    }
}
