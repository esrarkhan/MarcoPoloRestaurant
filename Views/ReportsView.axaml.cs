
using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using MarcoPoloRestaurant.Services;

namespace MarcoPoloRestaurant.Views;

public partial class ReportsView : UserControl
{
    private readonly ReportService reportService = new();

    public ReportsView()
    {
        InitializeComponent();

        // Default report: current month
        StartDateBox.SelectedDate =
            new DateTimeOffset(
                new DateTime(
                    DateTime.Today.Year,
                    DateTime.Today.Month,
                    1));

        EndDateBox.SelectedDate =
            new DateTimeOffset(DateTime.Today);

        LoadReport();
    }

    // Validate selected date range
    private bool GetDates(
        out DateTime start,
        out DateTime end)
    {
        start = StartDateBox.SelectedDate?.Date
                ?? DateTime.Today;

        end = EndDateBox.SelectedDate?.Date
              ?? DateTime.Today;

        if (start > end)
        {
            ShowMessage(
                "Start date cannot be after end date.",
                false);

            return false;
        }

        return true;
    }

    // Generate report
    private void LoadReport()
    {
        if (!GetDates(out DateTime start,
                      out DateTime end))
            return;

        try
        {
            var report =
                reportService.GetSalesReport(start, end);

            RevenueText.Text =
                $"Rs. {report.TotalRevenue:N0}";

            OrdersText.Text =
                report.TotalOrders.ToString();

            CompletedText.Text =
                report.CompletedOrders.ToString();

            CashText.Text =
                $"Rs. {report.CashSales:N0}";

            CardText.Text =
                $"Rs. {report.CardSales:N0}";

            AverageText.Text =
                $"Rs. {report.AverageOrderValue:N2}";

            // Calculate payment percentages
            decimal cashPercent =
                report.TotalRevenue == 0
                ? 0
                : report.CashSales /
                  report.TotalRevenue * 100;

            decimal cardPercent =
                report.TotalRevenue == 0
                ? 0
                : report.CardSales /
                  report.TotalRevenue * 100;

            CashBar.Value = (double)cashPercent;

            CardBar.Value = (double)cardPercent;

            CashPercentText.Text =
                $"Cash: {cashPercent:N1}%";

            CardPercentText.Text =
                $"Card: {cardPercent:N1}%";

            BestItemsList.ItemsSource =
                reportService.GetBestSellingItems(
                    start, end);

            ShowMessage(
                $"Report generated: " +
                $"{start:dd MMM yyyy} to " +
                $"{end:dd MMM yyyy}",
                true);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    private void Generate_Click(
        object? sender, RoutedEventArgs e)
    {
        LoadReport();
    }

    // Export and open CSV on macOS
    private void Export_Click(
        object? sender, RoutedEventArgs e)
    {
        if (!GetDates(out DateTime start,
                      out DateTime end))
            return;

        try
        {
            string path =
                reportService.ExportReport(start, end);

            ShowMessage(
                $"Report exported successfully: {path}",
                true);

            try
            {
                var process = new ProcessStartInfo
                {
                    FileName = "open",
                    UseShellExecute = false
                };

                process.ArgumentList.Add(path);

                Process.Start(process);
            }
            catch (Exception ex)
            {
                ShowMessage(
                    $"Report saved at {path}. " +
                    $"Could not open automatically: {ex.Message}",
                    false);
            }
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    private void ShowMessage(
        string message, bool success)
    {
        MessageText.Text = message;

        MessageText.Foreground =
            success ? Brushes.Green : Brushes.Red;
    }
}
