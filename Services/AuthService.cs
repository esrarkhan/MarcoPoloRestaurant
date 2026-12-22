
using MarcoPoloRestaurant.Data;
using MarcoPoloRestaurant.Models;

namespace MarcoPoloRestaurant.Services;

public class AuthService
{
    public User? Login(string username, string password)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            SELECT UserId, Username, PasswordHash, Role
            FROM Users
            WHERE Username = $username;
        ";

        cmd.Parameters.AddWithValue("$username", username);

        using var reader = cmd.ExecuteReader();

        if (!reader.Read())
            return null;

        string hash = reader.GetString(2);

        if (!BCrypt.Net.BCrypt.Verify(password, hash))
            return null;

        return new User
        {
            UserId = reader.GetInt32(0),
            Username = reader.GetString(1),
            Role = reader.GetString(3)
        };
    }
}
