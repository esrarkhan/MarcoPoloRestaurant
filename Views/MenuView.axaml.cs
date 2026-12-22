
using System;
using System.Linq;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using MarcoPoloRestaurant.Services;

namespace MarcoPoloRestaurant.Views;

public partial class MenuView : UserControl
{
    private readonly MenuService menuService = new();

    private List<Models.MenuItem> allItems = new();

    private int selectedId = 0;

    public MenuView()
    {
        InitializeComponent();
        menuService.SeedMenu();
        LoadMenu();
    }

    private void LoadMenu()
    {
        allItems = menuService.GetAllItems();
        ApplySearch();
    }

    private Models.MenuItem? ReadInput()
    {
        string name = NameBox.Text?.Trim() ?? "";

        string category =
            (CategoryBox.SelectedItem as ComboBoxItem)
            ?.Content?.ToString() ?? "";

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowMessage("Please enter food name.", false);
            return null;
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            ShowMessage("Please select a category.", false);
            return null;
        }

        if (!int.TryParse(PriceBox.Text, out int price)
            || price <= 0 || price > 1000000)
        {
            ShowMessage("Please enter a valid price.", false);
            return null;
        }

        return new Models.MenuItem
        {
            ItemId = selectedId,
            Name = name,
            Category = category,
            Price = price,
            IsAvailable = AvailableBox.IsChecked == true
        };
    }

    // Add new food item
    private void Add_Click(
        object? sender, RoutedEventArgs e)
    {
        var item = ReadInput();

        if (item == null)
            return;

        try
        {
            menuService.AddItem(item);

            ClearForm();
            LoadMenu();

            ShowMessage("Food item added successfully!", true);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    // Update existing food item
    private void Update_Click(
        object? sender, RoutedEventArgs e)
    {
        if (selectedId == 0)
        {
            ShowMessage("Please select a food item.", false);
            return;
        }

        var item = ReadInput();

        if (item == null)
            return;

        try
        {
            menuService.UpdateItem(item);

            ClearForm();
            LoadMenu();

            ShowMessage("Food item updated successfully!", true);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    // Delete food item
    private void Delete_Click(
        object? sender, RoutedEventArgs e)
    {
        if (selectedId == 0)
        {
            ShowMessage("Please select an item to delete.", false);
            return;
        }

        try
        {
            menuService.DeleteItem(selectedId);

            ClearForm();
            LoadMenu();

            ShowMessage("Food item deleted successfully!", true);
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
            when (ex.SqliteErrorCode == 19)
        {
            ShowMessage(
                "Item has related records. Mark it unavailable instead.",
                false);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    // Select an item from the list
    private void Menu_SelectionChanged(
        object? sender, SelectionChangedEventArgs e)
    {
        if (MenuList.SelectedItem is not Models.MenuItem item)
        {
            selectedId = 0;
            return;
        }

        selectedId = item.ItemId;

        NameBox.Text = item.Name;
        PriceBox.Text = item.Price.ToString();
        AvailableBox.IsChecked = item.IsAvailable;

        foreach (var category in CategoryBox.Items)
        {
            if (category is ComboBoxItem option &&
                option.Content?.ToString() == item.Category)
            {
                CategoryBox.SelectedItem = option;
                break;
            }
        }
    }

    // Search food using LINQ
    private void Search_Changed(
        object? sender, TextChangedEventArgs e)
    {
        if (MenuList != null)
            ApplySearch();
    }

    private void ApplySearch()
    {
        string search = SearchBox?.Text?.Trim() ?? "";

        var filteredItems = allItems
            .Where(item =>
                item.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase)
                ||
                item.Category.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        MenuList.ItemsSource = filteredItems;
    }

    // Clear form
    private void Clear_Click(
        object? sender, RoutedEventArgs e)
    {
        ClearForm();
        MessageText.Text = "";
    }

    private void ClearForm()
    {
        MenuList.SelectedItem = null;
        selectedId = 0;
        NameBox.Text = "";
        PriceBox.Text = "";
        CategoryBox.SelectedIndex = 0;
        AvailableBox.IsChecked = true;
    }

    private void ShowMessage(string message, bool success)
    {
        MessageText.Text = message;

        MessageText.Foreground =
            success ? Brushes.Green : Brushes.Red;
    }
}
