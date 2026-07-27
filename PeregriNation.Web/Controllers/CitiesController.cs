using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CitiesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CitiesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<City>>> GetCities([FromQuery] int skip = 0, [FromQuery] int take = 10)
    {
        var cities = await _context.Cities
            .Skip(skip)
            .Take(take)
            .ToListAsync();
        return Ok(cities);
    }

    [HttpGet("all/{countryId}")]
    public async Task<ActionResult<IEnumerable<City>>> GetCountryCities(int countryId)
    {
        var cities = await _context.Cities
            .Where(c => c.CountryId == countryId)
            .ToListAsync();
        return Ok(cities);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<City>> GetCityById(int id)
    {
        var city = await _context.Cities
            .Include(c => c.Attractions)
            .Include(c => c.Hotels)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (city == null)
            return NotFound();

        return Ok(city);
    }

    [HttpGet("name/{name}")]
    public async Task<ActionResult<City>> GetCityByName(string name)
    {
        var city = await _context.Cities
            .Include(c => c.Attractions)
            .Include(c => c.Hotels).Include(c => c.Name)
            .FirstOrDefaultAsync(c => c.Name == name);

        if (city == null)
            return NotFound();

        return Ok(city);
    }

    [HttpPost]
    public async Task<ActionResult<City>> CreateCity([FromBody] City city)
    {
        _context.Cities.Add(city);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetCityById), new { id = city.Id }, city);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCity(int id, [FromBody] City city)
    {
        var existingCity = await _context.Cities.FindAsync(id);
        if (existingCity == null)
            return NotFound();

        existingCity.Id = city.Id;
        existingCity.Name = city.Name;
        existingCity.CountryId  = city.CountryId;
        existingCity.GeonameId = city.GeonameId;
        existingCity.CountryAlpha2Code = city.CountryAlpha2Code;
        existingCity.Description = city.Description;
        existingCity.Latitude = city.Latitude;
        existingCity.Longitude = city.Longitude;
        existingCity.Timezone = city.Timezone;
        existingCity.FeatureCode = city.FeatureCode;
        existingCity.ImageUrl = city.ImageUrl;
        existingCity.UpdatedAt = DateTime.UtcNow;

        // TODO? Might need to update related entities (Attractions, Hotels) if they are included in the request body.

        await _context.SaveChangesAsync();
        return Ok(existingCity);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCity(int id)
    {
        var city = await _context.Cities.FindAsync(id);
        if (city == null)
            return NotFound();

        _context.Cities.Remove(city);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
