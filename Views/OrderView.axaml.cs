
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using MarcoPoloRestaurant.Models;
using MarcoPoloRestaurant.Services;

namespace MarcoPoloRestaurant.Views;

public partial class OrderView : UserControl
{
    private readonly MenuService menuService = new();

    private readonly OrderService orderService = new();

    private readonly ObservableCollection<CartItem> cart = new();

    private List<Models.MenuItem> availableItems = new();

    private string currentUsername = "";

    public OrderView()
    {
        InitializeComponent();

        CartList.ItemsSource = cart;

        LoadFood();

        UpdateTotal();
    }

    public OrderView(string username) : this()
    {
        currentUsername = username;
    }

    // Load available food from database
    private void LoadFood()
    {
        availableItems = menuService.GetAllItems()
            .Where(item => item.IsAvailable)
            .ToList();

        ApplySearch();
    }

    // Search using LINQ
    private void Search_Changed(
        object? sender, TextChangedEventArgs e)
    {
        if (FoodList != null)
            ApplySearch();
    }

    private void ApplySearch()
    {
        string search =
            FoodSearchBox?.Text?.Trim() ?? "";

        FoodList.ItemsSource = availableItems
            .Where(item =>
                item.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase)
                ||
                item.Category.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    // Add selected food to shopping cart
    private void AddToCart_Click(
        object? sender, RoutedEventArgs e)
    {
        if (FoodList.SelectedItem is not Models.MenuItem food)
        {
            ShowMessage("Please select a food item.", false);
            return;
        }

        decimal value = QuantityBox.Value ?? 1;

        if (value < 1 || value > 100 ||
            value != Math.Truncate(value))
        {
            ShowMessage("Enter a valid whole quantity.", false);
            return;
        }

        int quantity = (int)value;

        // Check if food is already in the cart
        var existing = cart.FirstOrDefault(
            item => item.ItemId == food.ItemId);

        if (existing != null)
        {
            if (existing.Quantity + quantity > 100)
            {
                ShowMessage(
                    "Maximum quantity per item is 100.", false);
                return;
            }

            existing.Quantity += quantity;
        }
        else
        {
            cart.Add(new CartItem
            {
                ItemId = food.ItemId,
                Name = food.Name,
                Price = food.Price,
                Quantity = quantity
            });
        }

        QuantityBox.Value = 1;

        UpdateTotal();

        ShowMessage(
            food.Name + " added to order.", true);
    }

    // Increase quantity
    private void Increase_Click(
        object? sender, RoutedEventArgs e)
    {
        if (CartList.SelectedItem is not CartItem item)
        {
            ShowMessage("Select an item from the cart.", false);
            return;
        }

        if (item.Quantity >= 100)
        {
            ShowMessage("Maximum quantity reached.", false);
            return;
        }

        item.Quantity++;

        UpdateTotal();
    }

    // Decrease quantity
    private void Decrease_Click(
        object? sender, RoutedEventArgs e)
    {
        if (CartList.SelectedItem is not CartItem item)
        {
            ShowMessage("Select an item from the cart.", false);
            return;
        }

        if (item.Quantity > 1)
            item.Quantity--;
        else
            cart.Remove(item);

        UpdateTotal();
    }

    // Remove selected food
    private void Remove_Click(
        object? sender, RoutedEventArgs e)
    {
        if (CartList.SelectedItem is not CartItem item)
        {
            ShowMessage("Select an item to remove.", false);
            return;
        }

        cart.Remove(item);

        UpdateTotal();

        ShowMessage("Item removed from order.", true);
    }

    // Automatic total calculation using LINQ
    private void UpdateTotal()
    {
        decimal total = cart.Sum(
            item => item.SubTotal);

        int quantity = cart.Sum(
            item => item.Quantity);

        TotalText.Text = $"Rs. {total:N0}";

        ItemCountText.Text =
            $"Total Items: {quantity}";
    }

    // Save customer order
    private void PlaceOrder_Click(
        object? sender, RoutedEventArgs e)
    {
        if (cart.Count == 0)
        {
            ShowMessage("Your order is empty.", false);
            return;
        }

        if (string.IsNullOrWhiteSpace(currentUsername))
        {
            ShowMessage("No logged-in user found.", false);
            return;
        }

        string customer =
            CustomerBox.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(customer))
            customer = "Walk-in Customer";

        decimal table = TableBox.Value ?? 0;

        if (table < 1 || table > 30 ||
            table != Math.Truncate(table))
        {
            ShowMessage("Enter a valid table number.", false);
            return;
        }

        try
        {
            var order = new Order
            {
                UserId = orderService.GetUserId(
                    currentUsername),

                CustomerName = customer,

                TableNumber = (int)table,

                OrderDate = DateTime.Now,

                Status = "Pending",

                Items = cart.ToList()
            };

            decimal total = order.TotalAmount;

            int orderId = orderService.CreateOrder(order);

            ClearForm();

            ShowMessage(
                $"Order #{orderId} placed successfully! " +
                $"Total: Rs. {total:N0}",
                true);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    // Clear entire order
    private void ClearOrder_Click(
        object? sender, RoutedEventArgs e)
    {
        ClearForm();

        ShowMessage("Order cleared.", true);
    }

    private void ClearForm()
    {
        cart.Clear();

        CustomerBox.Text = "";

        TableBox.Value = 1;

        QuantityBox.Value = 1;

        FoodSearchBox.Text = "";

        FoodList.SelectedItem = null;

        LoadFood();

        UpdateTotal();
    }

    private void ShowMessage(
        string message, bool success)
    {
        MessageText.Text = message;

        MessageText.Foreground =
            success ? Brushes.Green : Brushes.Red;
    }
}
