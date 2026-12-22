
using System;
using System.IO;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using MarcoPoloRestaurant.Models;
using MarcoPoloRestaurant.Services;

namespace MarcoPoloRestaurant.Views;

public partial class BillingView : UserControl
{
    private readonly BillingService billingService = new();

    private Bill? selectedBill;

    private string lastReceiptPath = "";

    public BillingView()
    {
        InitializeComponent();

        LoadOrders();
    }

    // Load all pending orders
    private void LoadOrders()
    {
        PendingList.ItemsSource =
            billingService.GetPendingOrders();
    }

    private void Refresh_Click(
        object? sender, RoutedEventArgs e)
    {
        ResetPayment();

        LoadOrders();

        ShowMessage("Orders refreshed.", true);
    }

    // Select an order
    private void Order_SelectionChanged(
        object? sender, SelectionChangedEventArgs e)
    {
        if (PendingList.SelectedItem is not Bill bill)
            return;

        selectedBill = bill;

        OrderInfoText.Text =
            $"Order #{bill.OrderId} | " +
            $"Table {bill.TableNumber} | " +
            bill.CustomerName;

        BillTotalText.Text =
            $"Rs. {bill.Amount:N0}";

        OrderItemsList.ItemsSource =
            billingService.GetOrderItems(bill.OrderId);

        ApplyPaymentMethod();

        CalculateChange();
    }

    private string GetPaymentMethod()
    {
        return PaymentBox.SelectedItem
            is ComboBoxItem item
            ? item.Content?.ToString() ?? "Cash"
            : "Cash";
    }

    private void Payment_Changed(
        object? sender, SelectionChangedEventArgs e)
    {
        if (ReceivedBox == null)
            return;

        ApplyPaymentMethod();
    }

    private void ApplyPaymentMethod()
    {
        bool card = GetPaymentMethod() == "Card";

        ReceivedBox.IsReadOnly = card;

        ReceivedBox.Text =
            card && selectedBill != null
            ? selectedBill.Amount.ToString("0")
            : "";

        CalculateChange();
    }

    private void Received_Changed(
        object? sender, TextChangedEventArgs e)
    {
        CalculateChange();
    }

    // Calculate change automatically
    private void CalculateChange()
    {
        if (ChangeText == null || ReceivedBox == null)
            return;

        if (selectedBill == null)
        {
            ChangeText.Text = "Rs. 0";
            return;
        }

        if (!decimal.TryParse(
            ReceivedBox.Text, out decimal received))
        {
            ChangeText.Text = "Rs. 0";
            return;
        }

        decimal change =
            received - selectedBill.Amount;

        if (change < 0)
        {
            ChangeText.Text =
                $"Due: Rs. {Math.Abs(change):N0}";

            ChangeText.Foreground = Brushes.Red;
        }
        else
        {
            ChangeText.Text =
                $"Rs. {change:N0}";

            ChangeText.Foreground = Brushes.Green;
        }
    }

    // Confirm payment
    private void Pay_Click(
        object? sender, RoutedEventArgs e)
    {
        if (selectedBill == null)
        {
            ShowMessage("Please select an order.", false);
            return;
        }

        if (!decimal.TryParse(
            ReceivedBox.Text, out decimal received)
            || received < 0
            || received != Math.Truncate(received))
        {
            ShowMessage("Enter a valid whole-rupee amount.", false);
            return;
        }

        if (received < selectedBill.Amount)
        {
            ShowMessage("Insufficient payment.", false);
            return;
        }

        Bill paidBill = selectedBill;

        paidBill.PaymentMethod = GetPaymentMethod();

        paidBill.ReceivedAmount = received;

        try
        {
            paidBill.BillId =
                billingService.ProcessPayment(paidBill);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
            return;
        }

        // Payment is already saved at this point
        lastReceiptPath = "";

        string message =
            $"Payment successful! Bill #{paidBill.BillId}. " +
            $"Change: Rs. {paidBill.Change:N0}";

        try
        {
            lastReceiptPath =
                billingService.GenerateReceipt(paidBill);

            message += " | Receipt generated.";
        }
        catch (Exception ex)
        {
            message += " | Receipt failed: " + ex.Message;
        }

        ResetPayment();

        LoadOrders();

        ShowMessage(message, true);
    }

    // Open receipt using macOS
    private void Receipt_Click(
        object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(lastReceiptPath)
            || !File.Exists(lastReceiptPath))
        {
            ShowMessage("No receipt available.", false);
            return;
        }

        try
        {
            var start = new ProcessStartInfo
            {
                FileName = "open",
                UseShellExecute = false
            };

            start.ArgumentList.Add(lastReceiptPath);

            Process.Start(start);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    private void ResetPayment()
    {
        selectedBill = null;

        PendingList.SelectedItem = null;

        OrderItemsList.ItemsSource = null;

        OrderInfoText.Text = "No order selected";

        BillTotalText.Text = "Rs. 0";

        ReceivedBox.Text = "";

        PaymentBox.SelectedIndex = 0;

        ReceivedBox.IsReadOnly = false;

        ChangeText.Text = "Rs. 0";

        ChangeText.Foreground = Brushes.DarkGreen;
    }

    private void ShowMessage(
        string message, bool success)
    {
        MessageText.Text = message;

        MessageText.Foreground =
            success ? Brushes.Green : Brushes.Red;
    }
}
