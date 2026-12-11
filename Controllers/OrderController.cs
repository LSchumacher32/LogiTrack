using LogiTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrderController(LogiTrackContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Order>>> GetAll() =>
        await db.Orders.AsNoTracking().Include(o => o.Items).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Order>> Get(int id)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderId == id);
        return order is null ? NotFound(new { message = $"Order {id} not found." }) : order;
    }

    [HttpPost]
    public async Task<ActionResult<Order>> Create(Order input)
    {
        var order = new Order
        {
            CustomerName = input.CustomerName,
            DatePlaced = input.DatePlaced == default ? DateTime.UtcNow : input.DatePlaced
        };

        foreach (var i in input.Items)
        {
            if (i.ItemId > 0)
            {
                var existing = await db.InventoryItems.FindAsync(i.ItemId);
                if (existing is null)
                    return BadRequest(new { message = $"Item {i.ItemId} does not exist." });
                order.AddItem(existing);
            }
            else
            {
                i.ItemId = 0;
                order.AddItem(i);
            }
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = order.OrderId }, order);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound(new { message = $"Order {id} not found." });
        db.Orders.Remove(order);
        await db.SaveChangesAsync();
        return NoContent();
    }
}