using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HotelsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public HotelsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Hotel>>> GetHotels([FromQuery] int? cityId, [FromQuery] int skip = 0, [FromQuery] int take = 10)
    {
        var query = _context.Hotels.AsQueryable();

        if (cityId.HasValue)
            query = query.Where(h => h.CityId == cityId);

        var hotels = await query
            .Include(h => h.City)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

        return Ok(hotels);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Hotel>> GetHotel(int id)
    {
        var hotel = await _context.Hotels
            .Include(h => h.City)
            .Include(h => h.Reviews)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hotel == null)
            return NotFound();

        return Ok(hotel);
    }

    [HttpPost]
    public async Task<ActionResult<Hotel>> CreateHotel([FromBody] Hotel hotel)
    {
        _context.Hotels.Add(hotel);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetHotel), new { id = hotel.Id }, hotel);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateHotel(int id, [FromBody] Hotel hotel)
    {
        var existing = await _context.Hotels.FindAsync(id);
        if (existing == null)
            return NotFound();

        existing.Name = hotel.Name;
        existing.Address = hotel.Address;
        existing.PhoneNumber = hotel.PhoneNumber;
        existing.Email = hotel.Email;
        existing.Website = hotel.Website;
        existing.Stars = hotel.Stars;
        existing.Description = hotel.Description;
        existing.Latitude = hotel.Latitude;
        existing.Longitude = hotel.Longitude;
        existing.ImageUrl = hotel.ImageUrl;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(existing);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteHotel(int id)
    {
        var hotel = await _context.Hotels.FindAsync(id);
        if (hotel == null)
            return NotFound();

        _context.Hotels.Remove(hotel);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
