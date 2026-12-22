
using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media;
using MarcoPoloRestaurant.Data;
using MarcoPoloRestaurant.Services;
using MarcoPoloRestaurant.Views;

namespace MarcoPoloRestaurant;

public partial class MainWindow : Window
{
    private readonly AuthService authService = new();

    public MainWindow()
{
    InitializeComponent();

    Database.Initialize();

    new MenuService().SeedMenu();
}

    private void Login_Click(
        object? sender, RoutedEventArgs e)
    {
        string username = UsernameBox.Text?.Trim() ?? "";
        string password = PasswordBox.Text ?? "";

        MessageText.Foreground = Brushes.Red;

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            MessageText.Text = "Please fill in all fields.";
            return;
        }

        try
        {
            var user = authService.Login(username, password);

            if (user != null)
            {
                var dashboard = new DashboardWindow(user);

                if (Application.Current?.ApplicationLifetime
                    is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    desktop.MainWindow = dashboard;
                }

                dashboard.Show();

                Close();
            }
            else
            {
                MessageText.Text =
                    "Invalid username or password.";
            }
        }
        catch (Exception ex)
        {
            MessageText.Text = "Login failed.";

            Console.WriteLine(ex.Message);
        }
    }
}
