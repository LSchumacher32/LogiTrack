using LogiTrack.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

new InventoryItem { Name = "Pallet Jack", Quantity = 12, Location = "Warehouse A" }.DisplayInfo();

var testOrder = new Order { OrderId = 1001, CustomerName = "Samir", DatePlaced = new DateTime(2025, 4, 5) };
testOrder.AddItem(new InventoryItem { ItemId = 1, Name = "Pallet Jack", Quantity = 12, Location = "Warehouse A" });
testOrder.AddItem(new InventoryItem { ItemId = 2, Name = "Forklift", Quantity = 2, Location = "Warehouse B" });
Console.WriteLine(testOrder.GetOrderSummary()); 
testOrder.RemoveItem(2);
Console.WriteLine(testOrder.GetOrderSummary());

using (var context = new LogiTrackContext())
{
    context.Database.Migrate();

    if (!context.InventoryItems.Any())
    {
        context.InventoryItems.Add(new InventoryItem
        {
            Name = "Pallet Jack",
            Quantity = 12,
            Location = "Warehouse A"
        });
        context.SaveChanges();
    }

    if (!context.Orders.Any())
    {
        var order = new Order { CustomerName = "Samir" };
        order.AddItem(new InventoryItem { Name = "Forklift", Quantity = 2, Location = "Warehouse B" });
        context.Orders.Add(order);
        context.SaveChanges();
    }

    foreach (var item in context.InventoryItems.AsNoTracking().ToList())
        item.DisplayInfo();

    var summaries = context.Orders.AsNoTracking()
        .Select(o => new { o.OrderId, o.CustomerName, o.DatePlaced, Count = o.Items.Count })
        .ToList();
    foreach (var s in summaries)
        Console.WriteLine($"Order #{s.OrderId} for {s.CustomerName} | Items: {s.Count} | Placed: {s.DatePlaced.ToString("M/d/yyyy", CultureInfo.InvariantCulture)}");
}