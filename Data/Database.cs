
using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace MarcoPoloRestaurant.Data;

public static class Database
{
    public static readonly string DbPath = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "MarcoPoloRestaurant",
        "marcopolo.db");

    public static SqliteConnection GetConnection()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);

        return new SqliteConnection(
            $"Data Source={DbPath};Foreign Keys=True");
    }

    public static void Initialize()
    {
        using var connection = GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Users (
                UserId INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS MenuItems (
                ItemId INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Category TEXT NOT NULL,
                Price INTEGER NOT NULL CHECK(Price > 0),
                IsAvailable INTEGER DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Orders (
                OrderId INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                OrderDate TEXT NOT NULL,
                TotalAmount INTEGER NOT NULL,
                Status TEXT DEFAULT 'Pending',
                FOREIGN KEY(UserId) REFERENCES Users(UserId)
            );

            CREATE TABLE IF NOT EXISTS OrderLines (
                OrderLineId INTEGER PRIMARY KEY AUTOINCREMENT,
                OrderId INTEGER NOT NULL,
                ItemId INTEGER NOT NULL,
                Quantity INTEGER NOT NULL CHECK(Quantity > 0),
                UnitPrice INTEGER NOT NULL,
                FOREIGN KEY(OrderId) REFERENCES Orders(OrderId),
                FOREIGN KEY(ItemId) REFERENCES MenuItems(ItemId)
            );

            CREATE TABLE IF NOT EXISTS Bills (
                BillId INTEGER PRIMARY KEY AUTOINCREMENT,
                OrderId INTEGER NOT NULL UNIQUE,
                Amount INTEGER NOT NULL,
                PaymentMethod TEXT NOT NULL,
                FOREIGN KEY(OrderId) REFERENCES Orders(OrderId)
            );
        ";

        cmd.ExecuteNonQuery();

        EnsureColumn(connection, "Orders",
    "CustomerName", "TEXT NOT NULL DEFAULT 'Walk-in'");

EnsureColumn(connection, "Orders",
    "TableNumber", "INTEGER NOT NULL DEFAULT 0");

        using var admin = connection.CreateCommand();

        admin.CommandText = @"
            INSERT OR IGNORE INTO Users
            (Username, PasswordHash, Role)
            VALUES ($username, $password, $role);
        ";

        admin.Parameters.AddWithValue("$username", "admin");
        admin.Parameters.AddWithValue("$password",
            BCrypt.Net.BCrypt.HashPassword("admin123"));
        admin.Parameters.AddWithValue("$role", "Admin");

        admin.ExecuteNonQuery();

        Console.WriteLine("Database initialized successfully.");
    }

private static void EnsureColumn(
    SqliteConnection connection,
    string table,
    string column,
    string definition)
{
    using var check = connection.CreateCommand();

    check.CommandText = $"PRAGMA table_info({table})";

    using (var reader = check.ExecuteReader())
    {
        while (reader.Read())
        {
            if (reader.GetString(1) == column)
                return;
        }
    }

    using var alter = connection.CreateCommand();

    alter.CommandText =
        $"ALTER TABLE {table} ADD COLUMN {column} {definition}";

    alter.ExecuteNonQuery();
}

}
