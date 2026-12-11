using LogiTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize]
public class InventoryController(LogiTrackContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<InventoryItem>>> GetAll() =>
        await db.InventoryItems.AsNoTracking().ToListAsync();

    [HttpPost]
    public async Task<ActionResult<InventoryItem>> Create(InventoryItem item)
    {
        item.ItemId = 0;
        item.OrderId = null;
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), new { id = item.ItemId }, item);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.InventoryItems.FindAsync(id);
        if (item is null) return NotFound(new { message = $"Item {id} not found." });
        db.InventoryItems.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}