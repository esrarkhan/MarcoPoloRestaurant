
using System;
using System.Linq;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MarcoPoloRestaurant.Models;
using MarcoPoloRestaurant.Services;

namespace MarcoPoloRestaurant.Views;

public partial class HistoryView : UserControl
{
    private readonly ReportService reportService = new();

    private readonly BillingService billingService = new();

    private List<OrderRecord> allOrders = new();

    public HistoryView()
    {
        InitializeComponent();

        LoadHistory();
    }

    private void LoadHistory()
    {
        allOrders = reportService.GetOrderHistory();

        ApplyFilters();
    }

    // Search and filter using LINQ
    private void ApplyFilters()
    {
        if (HistoryList == null ||
            SearchBox == null ||
            StatusBox == null ||
            CountText == null)
            return;

        string search =
            SearchBox.Text?.Trim() ?? "";

        string status =
            (StatusBox.SelectedItem as ComboBoxItem)
            ?.Content?.ToString() ?? "All Orders";

        var filtered = allOrders
            .Where(order =>
                order.CustomerName.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase)
                ||
                order.OrderId.ToString().Contains(search))
            .Where(order =>
                status == "All Orders"
                || order.Status == status)
            .ToList();

        HistoryList.ItemsSource = filtered;

        CountText.Text =
            $"Total records: {filtered.Count}";

        DetailsText.Text =
            "Select an order to view its details.";

        ItemsList.ItemsSource = null;
    }

    private void Search_Changed(
        object? sender, TextChangedEventArgs e)
    {
        ApplyFilters();
    }

    private void Filter_Changed(
        object? sender, SelectionChangedEventArgs e)
    {
        ApplyFilters();
    }

    private void Refresh_Click(
        object? sender, RoutedEventArgs e)
    {
        LoadHistory();
    }

    // Display selected order details
    private void Order_SelectionChanged(
        object? sender, SelectionChangedEventArgs e)
    {
        if (HistoryList.SelectedItem
            is not OrderRecord order)
        {
            ItemsList.ItemsSource = null;
            return;
        }

        DetailsText.Text =
            $"Order #{order.OrderId} | " +
            $"Customer: {order.CustomerName} | " +
            $"Table: {order.TableNumber} | " +
            $"Staff: {order.Username} | " +
            $"Status: {order.Status}";

        ItemsList.ItemsSource =
            billingService.GetOrderItems(order.OrderId);
    }
}
