using LogiTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InventoryController : ControllerBase
{
    private const string InventoryCacheKey = "inventory_list";
    private readonly LogiTrackContext _context;
    private readonly IMemoryCache _cache;

    public InventoryController(LogiTrackContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var sw = Stopwatch.StartNew();

        if (!_cache.TryGetValue(InventoryCacheKey, out List<InventoryItem>? items))
        {
            items = await _context.InventoryItems.AsNoTracking().ToListAsync();

            var options = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromSeconds(30));
            _cache.Set(InventoryCacheKey, items, options);

            Response.Headers["X-Cache"] = "MISS";
        }
        else
        {
            Response.Headers["X-Cache"] = "HIT";
        }

        sw.Stop();
        Response.Headers["X-Elapsed-Ms"] = sw.Elapsed.TotalMilliseconds.ToString("F2");
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Add([FromBody] InventoryItem item)
    {
        _context.InventoryItems.Add(item);
        await _context.SaveChangesAsync();
        _cache.Remove(InventoryCacheKey);

        return CreatedAtAction(nameof(GetAll), new { id = item.ItemId }, item);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.InventoryItems.FindAsync(id);
        if (item is null) return NotFound();

        _context.InventoryItems.Remove(item);
        await _context.SaveChangesAsync();
        _cache.Remove(InventoryCacheKey);

        return NoContent();
    }
}