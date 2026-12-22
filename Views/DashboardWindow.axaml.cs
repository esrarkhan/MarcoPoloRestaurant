
using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media;
using MarcoPoloRestaurant.Models;
using MarcoPoloRestaurant.Services;

namespace MarcoPoloRestaurant.Views;

public partial class DashboardWindow : Window
{
    private readonly DashboardService dashboardService = new();

    private readonly User currentUser;

    private readonly object? dashboardContent;

    public DashboardWindow() : this(new User())
    {
    }

    public DashboardWindow(User user)
    {
        InitializeComponent();

        currentUser = user;

        dashboardContent = MainContent.Content;

        WelcomeText.Text = $"Welcome back, {user.Username}";

        RoleText.Text = user.Role;

        LoadStatistics();
    }

    // Load dashboard statistics
    private void LoadStatistics()
    {
        try
        {
            SalesText.Text =
                $"Rs. {dashboardService.GetTodaySales():N0}";

            OrdersText.Text =
                dashboardService.GetTotalOrders().ToString();

            MenuText.Text =
                dashboardService.GetMenuItems().ToString();

            PendingText.Text =
                dashboardService.GetPendingOrders().ToString();
        }
        catch (Exception ex)
        {
            WelcomeText.Text = "Unable to load statistics.";

            Console.WriteLine(ex.Message);
        }
    }

    // Dashboard navigation
    private void Dashboard_Click(
        object? sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Dashboard";

        MainContent.Content = dashboardContent;

        LoadStatistics();
    }

    // Menu Management
    private void Menu_Click(
        object? sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Menu Management";

        MainContent.Content = new MenuView();
    }

    // New Order Management
    private void Order_Click(
        object? sender, RoutedEventArgs e)
    {
        PageTitle.Text = "New Order";

        MainContent.Content =
            new OrderView(currentUser.Username);
    }

    // Billing Management
   private void Billing_Click(
    object? sender, RoutedEventArgs e)
{
    PageTitle.Text = "Billing System";

    MainContent.Content = new BillingView();
}

    // Order History
    private void History_Click(
    object? sender, RoutedEventArgs e)
{
    PageTitle.Text = "Order History";

    MainContent.Content = new HistoryView();
}

    // Sales Reports
    private void Reports_Click(
    object? sender, RoutedEventArgs e)
{
    PageTitle.Text = "Sales Reports";

    MainContent.Content = new ReportsView();
}

    // Temporary page for upcoming modules
    private void ShowPage(string title)
    {
        PageTitle.Text = title;

        MainContent.Content = new Border
        {
            Background = Brushes.White,

            CornerRadius = new CornerRadius(12),

            Padding = new Thickness(30),

            Child = new StackPanel
            {
                Spacing = 15,

                Children =
                {
                    new TextBlock
                    {
                        Text = title,
                        FontSize = 26,
                        FontWeight = FontWeight.Bold
                    },

                    new TextBlock
                    {
                        Text = "This module will be implemented next.",
                        FontSize = 16
                    }
                }
            }
        };
    }

    // Logout
    private void Logout_Click(
        object? sender, RoutedEventArgs e)
    {
        var loginWindow = new MainWindow();

        if (Application.Current?.ApplicationLifetime
            is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = loginWindow;
        }

        loginWindow.Show();

        Close();
    }
}
