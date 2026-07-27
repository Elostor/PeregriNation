using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttractionsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AttractionsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Attraction>>> GetAttractions([FromQuery] int? cityId, [FromQuery] int skip = 0, [FromQuery] int take = 20)
    {
        var query = _context.Attractions.AsQueryable();

        if (cityId.HasValue)
            query = query.Where(a => a.CityId == cityId);

        var attractions = await query
            .Include(a => a.City)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

        return Ok(attractions);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Attraction>> GetAttraction(int id)
    {
        var attraction = await _context.Attractions
            .Include(a => a.City)
            .Include(a => a.Reviews)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (attraction == null)
            return NotFound();

        return Ok(attraction);
    }

    [HttpPost]
    public async Task<ActionResult<Attraction>> CreateAttraction([FromBody] Attraction attraction)
    {
        _context.Attractions.Add(attraction);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAttraction), new { id = attraction.Id }, attraction);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAttraction(int id, [FromBody] Attraction attraction)
    {
        var existing = await _context.Attractions.FindAsync(id);
        if (existing == null)
            return NotFound();

        existing.Name = attraction.Name;
        existing.Description = attraction.Description;
        existing.Kinds = attraction.Kinds;
        existing.Latitude = attraction.Latitude;
        existing.Longitude = attraction.Longitude;
        existing.Address = attraction.Address;
        existing.ImageUrl = attraction.ImageUrl;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(existing);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAttraction(int id)
    {
        var attraction = await _context.Attractions.FindAsync(id);
        if (attraction == null)
            return NotFound();

        _context.Attractions.Remove(attraction);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
