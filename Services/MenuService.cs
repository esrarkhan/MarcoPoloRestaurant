
using System;
using System.Collections.Generic;
using MarcoPoloRestaurant.Data;
using MarcoPoloRestaurant.Models;

namespace MarcoPoloRestaurant.Services;

public class MenuService
{
    // READ: Retrieve all food items
    public List<MenuItem> GetAllItems()
    {
        var items = new List<MenuItem>();

        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText =
            "SELECT * FROM MenuItems ORDER BY ItemId";

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            items.Add(new MenuItem
            {
                ItemId = reader.GetInt32(0),
                Name = reader.GetString(1),
                Category = reader.GetString(2),
                Price = reader.GetInt32(3),
                IsAvailable = reader.GetInt32(4) == 1
            });
        }

        return items;
    }

    // CREATE: Add a new food item
    public void AddItem(MenuItem item)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            INSERT INTO MenuItems
            (Name, Category, Price, IsAvailable)
            VALUES ($name, $category, $price, $available);
        ";

        cmd.Parameters.AddWithValue("$name", item.Name);
        cmd.Parameters.AddWithValue("$category", item.Category);
        cmd.Parameters.AddWithValue("$price", item.Price);
        cmd.Parameters.AddWithValue(
            "$available", item.IsAvailable ? 1 : 0);

        cmd.ExecuteNonQuery();
    }

    // UPDATE: Modify an existing food item
    public void UpdateItem(MenuItem item)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            UPDATE MenuItems
            SET Name = $name,
                Category = $category,
                Price = $price,
                IsAvailable = $available
            WHERE ItemId = $id;
        ";

        cmd.Parameters.AddWithValue("$id", item.ItemId);
        cmd.Parameters.AddWithValue("$name", item.Name);
        cmd.Parameters.AddWithValue("$category", item.Category);
        cmd.Parameters.AddWithValue("$price", item.Price);
        cmd.Parameters.AddWithValue(
            "$available", item.IsAvailable ? 1 : 0);

        cmd.ExecuteNonQuery();
    }

    // DELETE: Remove an unused food item
    public void DeleteItem(int id)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText =
            "DELETE FROM MenuItems WHERE ItemId = $id";

        cmd.Parameters.AddWithValue("$id", id);

        cmd.ExecuteNonQuery();
    }

    // Insert sample restaurant menu
    public void SeedMenu()
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();
        using var cmd = connection.CreateCommand();

        cmd.Transaction = transaction;

        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS AppSettings (
                SettingKey TEXT PRIMARY KEY
            );

            INSERT OR IGNORE INTO AppSettings
            VALUES ('SampleMenuCreated');
        ";

        cmd.ExecuteNonQuery();

        cmd.CommandText = "SELECT changes();";

        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
        {
            transaction.Commit();
            return;
        }

        cmd.CommandText = "SELECT COUNT(*) FROM MenuItems";

        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
        {
            cmd.CommandText = @"
                INSERT INTO MenuItems
                (Name, Category, Price, IsAvailable)
                VALUES
                ('Chicken Karahi', 'Pakistani', 1800, 1),
                ('Mutton Karahi', 'Pakistani', 2800, 1),
                ('Chicken Biryani', 'Rice', 450, 1),
                ('Chicken Handi', 'Pakistani', 1600, 1),
                ('Chicken Tikka', 'BBQ', 550, 1),
                ('Seekh Kebab', 'BBQ', 400, 1),
                ('Zinger Burger', 'Fast Food', 650, 1),
                ('Chicken Pizza', 'Fast Food', 1450, 1),
                ('Alfredo Pasta', 'Continental', 950, 1),
                ('French Fries', 'Snacks', 300, 1),
                ('Mint Margarita', 'Drinks', 350, 1),
                ('Soft Drink', 'Drinks', 150, 1);
            ";

            cmd.ExecuteNonQuery();
        }

        transaction.Commit();
    }
}
