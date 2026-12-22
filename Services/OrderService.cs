
using System;
using System.Linq;
using System.Globalization;
using MarcoPoloRestaurant.Data;
using MarcoPoloRestaurant.Models;

namespace MarcoPoloRestaurant.Services;

public class OrderService
{
    // Find the currently logged-in user's ID
    public int GetUserId(string username)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            SELECT UserId FROM Users
            WHERE Username = $username
        ";

        cmd.Parameters.AddWithValue("$username", username);

        var result = cmd.ExecuteScalar();

        if (result == null)
            throw new Exception("User not found.");

        return Convert.ToInt32(result);
    }

    // Save a complete customer order
    public int CreateOrder(Order order)
    {
        if (order.Items.Count == 0)
            throw new Exception("The shopping cart is empty.");

        if (order.TableNumber <= 0)
            throw new Exception("Invalid table number.");

        using var connection = Database.GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        try
        {
            // Verify food availability and current prices
            foreach (var item in order.Items)
            {
                if (item.Quantity <= 0)
                    throw new Exception("Invalid quantity.");

                using var check = connection.CreateCommand();

                check.Transaction = transaction;

                check.CommandText = @"
                    SELECT Price FROM MenuItems
                    WHERE ItemId = $id
                    AND IsAvailable = 1
                ";

                check.Parameters.AddWithValue(
                    "$id", item.ItemId);

                var price = check.ExecuteScalar();

                if (price == null)
                    throw new Exception(
                        item.Name + " is no longer available.");

                if (Convert.ToInt32(price) != item.Price)
                    throw new Exception(
                        "Price changed for " + item.Name +
                        ". Clear the cart and add it again.");
            }

            // Insert main order
            using var cmd = connection.CreateCommand();

            cmd.Transaction = transaction;

            cmd.CommandText = @"
                INSERT INTO Orders
                (
                    UserId,
                    CustomerName,
                    TableNumber,
                    OrderDate,
                    TotalAmount,
                    Status
                )
                VALUES
                (
                    $userId,
                    $customer,
                    $table,
                    $date,
                    $total,
                    $status
                );
            ";

            cmd.Parameters.AddWithValue(
                "$userId", order.UserId);

            cmd.Parameters.AddWithValue(
                "$customer", order.CustomerName);

            cmd.Parameters.AddWithValue(
                "$table", order.TableNumber);

            cmd.Parameters.AddWithValue(
                "$date",
                order.OrderDate.ToString(
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture));

            cmd.Parameters.AddWithValue(
                "$total", Convert.ToInt64(order.TotalAmount));

            cmd.Parameters.AddWithValue(
                "$status", "Pending");

            cmd.ExecuteNonQuery();

            // Retrieve generated order ID
            cmd.CommandText = "SELECT last_insert_rowid();";

            int orderId =
                Convert.ToInt32(cmd.ExecuteScalar());

            // Save individual food items
            foreach (var item in order.Items)
            {
                using var line = connection.CreateCommand();

                line.Transaction = transaction;

                line.CommandText = @"
                    INSERT INTO OrderLines
                    (
                        OrderId,
                        ItemId,
                        Quantity,
                        UnitPrice
                    )
                    VALUES
                    (
                        $orderId,
                        $itemId,
                        $quantity,
                        $price
                    );
                ";

                line.Parameters.AddWithValue(
                    "$orderId", orderId);

                line.Parameters.AddWithValue(
                    "$itemId", item.ItemId);

                line.Parameters.AddWithValue(
                    "$quantity", item.Quantity);

                line.Parameters.AddWithValue(
                    "$price", item.Price);

                line.ExecuteNonQuery();
            }

            transaction.Commit();

            return orderId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}
