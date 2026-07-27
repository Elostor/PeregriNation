using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CountriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CountriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Country>>> GetCountries()
    {
        var countries = await _context.Countries
            .Include(c => c.Cities)
            .ToListAsync();

        return Ok(countries);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Country>> GetCountry(int id)
    {
        var country = await _context.Countries
            .Include(c => c.Cities)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (country == null)
            return NotFound();

        return Ok(country);
    }

    [HttpGet("name/{name}")]
    public async Task<ActionResult<Country>> GetCountryByName(string name)
    {
        var country = await _context.Countries
            .Include(c => c.Cities)
            .FirstOrDefaultAsync(c => c.Name == name);

        if (country == null)
            return NotFound();

        return Ok(country);
    }

    [HttpGet("id-by-name/{name}")]
    public async Task<ActionResult<int>> GetCountryIdByName(string name)
    {
        var country = await GetCountryByName(name);
        var id = country.Value?.Id;

        if (id == null)
            return NotFound();

        return Ok(id);
    }
    [HttpGet("by-code/{code}")]
    public async Task<ActionResult<Country>> GetCountryByCode(string code)
    {
        var country = await _context.Countries
            .Include(c => c.Cities)
            .FirstOrDefaultAsync(c => c.Alpha2Code == code);

        if (country == null)
            return NotFound();

        return Ok(country);
    }
}
