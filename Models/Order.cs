
using System;
using System.Collections.Generic;
using System.Linq;

namespace MarcoPoloRestaurant.Models;

public class Order
{
    public int OrderId { get; set; }

    public int UserId { get; set; }

    public string CustomerName { get; set; } = "";

    public int TableNumber { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.Now;

    public string Status { get; set; } = "Pending";

    public List<CartItem> Items { get; set; } = new();

    public decimal TotalAmount =>
        Items.Sum(item => item.SubTotal);
}
