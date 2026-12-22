
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using MarcoPoloRestaurant.Data;
using MarcoPoloRestaurant.Models;

namespace MarcoPoloRestaurant.Services;

public class BillingService
{
    // Retrieve unpaid orders
    public List<Bill> GetPendingOrders()
    {
        var orders = new List<Bill>();

        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            SELECT OrderId, CustomerName,
                   TableNumber, OrderDate, TotalAmount
            FROM Orders
            WHERE Status = 'Pending'
            AND NOT EXISTS (
                SELECT 1 FROM Bills
                WHERE Bills.OrderId = Orders.OrderId
            )
            ORDER BY OrderId DESC;
        ";

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            orders.Add(new Bill
            {
                OrderId = reader.GetInt32(0),
                CustomerName = reader.GetString(1),
                TableNumber = reader.GetInt32(2),
                OrderDate = reader.GetString(3),
                Amount = reader.GetInt64(4)
            });
        }

        return orders;
    }

    // Retrieve food items belonging to an order
    public List<CartItem> GetOrderItems(int orderId)
    {
        var items = new List<CartItem>();

        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            SELECT MenuItems.ItemId,
                   MenuItems.Name,
                   OrderLines.UnitPrice,
                   OrderLines.Quantity
            FROM OrderLines
            INNER JOIN MenuItems
            ON OrderLines.ItemId = MenuItems.ItemId
            WHERE OrderLines.OrderId = $id;
        ";

        cmd.Parameters.AddWithValue("$id", orderId);

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            items.Add(new CartItem
            {
                ItemId = reader.GetInt32(0),
                Name = reader.GetString(1),
                Price = reader.GetInt32(2),
                Quantity = reader.GetInt32(3)
            });
        }

        return items;
    }

    // Record payment and complete the order
    public int ProcessPayment(Bill bill)
    {
        if (bill.PaymentMethod != "Cash" &&
            bill.PaymentMethod != "Card")
            throw new Exception("Invalid payment method.");

        using var connection = Database.GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        // Verify the order and amount
        using var check = connection.CreateCommand();

        check.Transaction = transaction;

        check.CommandText = @"
            SELECT TotalAmount FROM Orders
            WHERE OrderId = $id
            AND Status = 'Pending';
        ";

        check.Parameters.AddWithValue("$id", bill.OrderId);

        var result = check.ExecuteScalar();

        if (result == null)
            throw new Exception("Order is no longer pending.");

        decimal actualAmount = Convert.ToDecimal(result);

        if (bill.Amount != actualAmount)
            throw new Exception("Order amount has changed.");

        if (bill.ReceivedAmount < actualAmount)
            throw new Exception("Insufficient payment.");

        if (bill.PaymentMethod == "Card" &&
            bill.ReceivedAmount != actualAmount)
            throw new Exception("Card payment must match total.");

        // Save bill
        using var cmd = connection.CreateCommand();

        cmd.Transaction = transaction;

        cmd.CommandText = @"
            INSERT INTO Bills
            (OrderId, Amount, PaymentMethod)
            VALUES ($id, $amount, $method);
        ";

        cmd.Parameters.AddWithValue("$id", bill.OrderId);
        cmd.Parameters.AddWithValue(
            "$amount", Convert.ToInt64(actualAmount));

        cmd.Parameters.AddWithValue(
            "$method", bill.PaymentMethod);

        cmd.ExecuteNonQuery();

        cmd.CommandText = "SELECT last_insert_rowid();";

        int billId = Convert.ToInt32(cmd.ExecuteScalar());

        // Update order status
        using var update = connection.CreateCommand();

        update.Transaction = transaction;

        update.CommandText = @"
            UPDATE Orders
            SET Status = 'Completed'
            WHERE OrderId = $id
            AND Status = 'Pending';
        ";

        update.Parameters.AddWithValue("$id", bill.OrderId);

        if (update.ExecuteNonQuery() != 1)
            throw new Exception("Unable to complete order.");

        transaction.Commit();

        return billId;
    }

    // Generate a text receipt
    public string GenerateReceipt(Bill bill)
    {
        var items = GetOrderItems(bill.OrderId);

        var receipt = new StringBuilder();

        receipt.AppendLine("========================================");
        receipt.AppendLine("          MARCO POLO RESTAURANT");
        receipt.AppendLine("               SALES RECEIPT");
        receipt.AppendLine("========================================");

        receipt.AppendLine($"Bill No: {bill.BillId}");
        receipt.AppendLine($"Order No: {bill.OrderId}");
        receipt.AppendLine($"Customer: {bill.CustomerName}");
        receipt.AppendLine($"Table: {bill.TableNumber}");
        receipt.AppendLine($"Date: {DateTime.Now:dd-MM-yyyy HH:mm}");

        receipt.AppendLine("----------------------------------------");

        foreach (var item in items)
        {
            receipt.AppendLine(item.Name);

            receipt.AppendLine(
                $"{item.Quantity} x Rs. {item.Price:N0}" +
                $" = Rs. {item.SubTotal:N0}");
        }

        receipt.AppendLine("----------------------------------------");

        receipt.AppendLine($"Total: Rs. {bill.Amount:N0}");
        receipt.AppendLine($"Payment: {bill.PaymentMethod}");
        receipt.AppendLine($"Received: Rs. {bill.ReceivedAmount:N0}");
        receipt.AppendLine($"Change: Rs. {bill.Change:N0}");
        receipt.AppendLine("Status: PAID");

        receipt.AppendLine("========================================");
        receipt.AppendLine("       Thank you for visiting!");
        receipt.AppendLine("========================================");

        string folder = Path.Combine(
            Path.GetDirectoryName(Database.DbPath)!,
            "Receipts");

        Directory.CreateDirectory(folder);

        string path = Path.Combine(
            folder, $"Receipt_{bill.BillId}.txt");

        File.WriteAllText(path, receipt.ToString());

        return path;
    }
}
