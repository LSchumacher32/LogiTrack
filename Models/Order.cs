using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace LogiTrack.Models;

public class Order
{
    [Key]
    public int OrderId { get; set; }

    [Required]
    public string CustomerName { get; set; } = string.Empty;

    public DateTime DatePlaced { get; set; } = DateTime.UtcNow;

    public List<InventoryItem> Items { get; set; } = new();

    public void AddItem(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.ItemId != 0 && Items.Any(i => i.ItemId == item.ItemId)) return;
        Items.Add(item);
    }

    public bool RemoveItem(int itemId) => Items.RemoveAll(i => i.ItemId == itemId) > 0;

    public string GetOrderSummary() =>
        $"Order #{OrderId} for {CustomerName} | Items: {Items.Count} | Placed: {DatePlaced.ToString("M/d/yyyy", CultureInfo.InvariantCulture)}";
}