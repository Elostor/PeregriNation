using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PeregriNation.Business;
using PeregriNation.DataAccess;
using PeregriNation.Entities;
using System.Diagnostics.Metrics;

namespace PeregriNation.Web.Controllers;


/// Admin-only endpoints for system management and data import
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public class AdminController : ControllerBase
{
    private readonly ICountryService _countryService;
    private readonly IAttractionService _attractionService;
    private readonly IWikipediaService _wikipediaService;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminController> _logger;
    private readonly ICityNameService _cityNameService;

    public AdminController(
        ICountryService countryService,
        IAttractionService attractionService,
        IWikipediaService wikipediaService,
        ApplicationDbContext context,
        ILogger<AdminController> logger,
        ICityNameService cityNameService)
    {
        _countryService = countryService;
        _attractionService = attractionService;
        _wikipediaService = wikipediaService;   
        _context = context;
        _logger = logger;
        _cityNameService = cityNameService;
    }

    /// Import all countries from Countries.dev API to database
    [HttpPost("import-countries")]
    public async Task<ActionResult> ImportCountries()
    {
        try
        {
            _logger.LogInformation("Started importing countries...");

            var countries = await _countryService.GetAllCountriesAsync();

            if (countries == null || countries.Count == 0)
                return BadRequest("No countries found from external API");

            var existingCountries = _context.Countries.ToList();
            int addedCount = 0;
            int skippedCount = 0;

            foreach (var country in countries)
            {
                // Duplicate check
                var exists = existingCountries.Any(c => 
                    c.Alpha2Code == country.Alpha2Code && !string.IsNullOrEmpty(country.Alpha2Code));

                if (exists)
                {
                    skippedCount++;
                    continue;
                }

                var dbCountry = new Country
                {
                    Name = country.Name,
                    Alpha2Code = country.Alpha2Code,
                    Capital = country.Capital,
                    Region = country.Region,
                    Subregion = country.Subregion,
                    Area = country.Area,
                    Timezones = country.Timezones,
                    Population = country.Population,
                    Latitude = country.Latitude,
                    Longitude = country.Longitude,
                    //Languages = country.Languages,
                    //Currencies = country.Currencies,
                    Flag = country.Flag,
                    //Flags = country.Flags,
                };

                _context.Countries.Add(dbCountry);
                addedCount++;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation($"Countries imported successfully. Added: {addedCount}, Skipped: {skippedCount}");

            return Ok(new
            {
                message = "Countries imported successfully",
                added = addedCount,
                skipped = skippedCount,
                total = countries.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error importing countries: {ex.Message}");
            return StatusCode(500, new { message = "Error importing countries", error = ex.Message });
        }
    }


    /// Import all cities for a specific country from Countries.dev API. countryCode is Alpha-2 code

    [HttpPost("import-cities")]
    public async Task<ActionResult> ImportCities([FromQuery] string countryCode, [FromQuery] int countryId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Length != 2)
                return BadRequest("Valid country code required (e.g., TR)");

            var country = await _context.Countries
                .FirstOrDefaultAsync(c => c.Alpha2Code == countryCode);

            if (country == null)
                return BadRequest($"No country found with code {countryCode}");

            var countryInnerId = country.Id;

            _logger.LogInformation($"Started importing cities for country: {countryCode}");

            var stateNames = await _cityNameService.GetAllStateNamesAsync(countryCode);

            if (stateNames == null || stateNames.Count == 0)
                return BadRequest($"No cities found for country code: {countryCode}");

            var existingCities = _context.Cities.ToList();
            int addedCount = 0;
            int skippedCount = 0;

            foreach (var stateName in stateNames)
            {
                // Duplicate check
                var exists = existingCities.Any(c => 
                    c.Name == stateName);

                if (exists)
                {
                    skippedCount++;
                    continue;
                }

                if(addedCount + skippedCount == 5)
                {
                    break;
                }

                await Task.Delay(1000);
                var city = _countryService.GetCityByNameAsync(stateName, country.Alpha2Code).Result;

                var (description, imageUrl) = await _wikipediaService.GetCitySummaryAsync(city.Name);

                var dbCity = new City
                {
                    CountryId = countryInnerId,
                    GeonameId = city.GeonameId,
                    Name = city.Name,
                    CountryAlpha2Code = city.CountryAlpha2Code,
                    Latitude = city.Latitude,
                    Longitude = city.Longitude,
                    Population = city.Population,
                    Timezone = city.Timezone,
                    FeatureCode = city.FeatureCode,
                    Description = description,
                    ImageUrl = imageUrl
                };

                _context.Cities.Add(dbCity);
                addedCount++;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation($"Cities imported for {countryCode}. Added: {addedCount}, Skipped: {skippedCount}");

            return Ok(new
            {
                message = $"Cities imported successfully for {countryCode}",
                added = addedCount,
                skipped = skippedCount,
                total = addedCount + skippedCount
            });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error importing cities: {ex.Message}");
            return StatusCode(500, new { message = "Error importing cities", error = ex.Message });
        }
    }


    /// Import attractions for a specific city from OpenTripMap API. limit is the maximum num of attractions to import
    [HttpPost("import-attractions")]
    public async Task<ActionResult> ImportAttractions([FromQuery] int? cityId, [FromQuery] int limit)
    {
        try
        {
            if (cityId == null)
                return BadRequest("City ID (GeonameId) is required");

            _logger.LogWarning($"Started importing attractions for city: {cityId}");

            // Get city from database
            var city = _context.Cities.FirstOrDefault(c => c.GeonameId == cityId);
            if (city == null)
            {
                _logger.LogWarning($"City with Id {cityId} not found");
                return NotFound($"City with Id {cityId} not found");
                
            }
                

            // Fetch attractions from OpenTripMap
            var attractionXids = await _attractionService.GetAttractionsByCityAsync(
                city.Latitude, 
                city.Longitude, 
                limit);

            if (attractionXids == null || attractionXids.Count == 0)
                return BadRequest($"No attractions found for city: {city.Name}");

            var existingAttractions = _context.Attractions.ToList();
            int addedCount = 0;
            int skippedCount = 0;

            foreach (var attractionXid in attractionXids)
            {
                // Duplicate check: check by name and city
                var exists = existingAttractions.Any(a => 
                    a.XId == attractionXid && 
                    a.CityId == city.Id);

                _logger.LogWarning($"Working on Xid: {attractionXid}");

                if (exists)
                {
                    skippedCount++;
                    continue;
                }

                var attraction = await _attractionService.GetAttractionDetailsAsync(attractionXid);
                attraction.CityId = city.Id;
                _context.Attractions.Add(attraction);
                addedCount++;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation($"Attractions imported for {city.Name}. Added: {addedCount}, Skipped: {skippedCount}");

            return Ok(new
            {
                message = $"Attractions imported successfully for {city.Name}",
                city = city.Name,
                added = addedCount,
                skipped = skippedCount,
                total = addedCount + skippedCount
            });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error importing attractions: {ex.Message}");
            return StatusCode(500, new { message = "Error importing attractions", error = ex.Message });
        }
    }

    /// Add a hotel manually
    [HttpPost("add-hotel")]
    public async Task<IActionResult> AddHotel([FromBody] CreateHotelRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Name) || request.CityId <= 0)
                return BadRequest(new { message = "Hotel name and city ID are required" });

            // Check if city exists
            var city = await _context.Cities.FindAsync(request.CityId);
            if (city == null)
                return NotFound(new { message = "City not found" });

            // Check if hotel already exists
            var existing = await _context.Hotels.FirstOrDefaultAsync(h => h.Name == request.Name && h.CityId == request.CityId);
            if (existing != null)
                return BadRequest(new { message = "Hotel already exists" });

            var hotel = new Hotel
            {
                Name = request.Name,
                CityId = request.CityId,
                Address = request.Address ?? string.Empty,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                Website = request.Website,
                Stars = request.Stars ?? 3,
                Description = request.Description,
                ImageUrl = request.ImageUrl,
                Latitude = request.Latitude ?? city.Latitude,
                Longitude = request.Longitude ?? city.Longitude,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Hotels.Add(hotel);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Hotel '{request.Name}' added successfully");
            return CreatedAtAction(nameof(AddHotel), new { id = hotel.Id }, hotel);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error adding hotel: {ex.Message}");
            return BadRequest(new { message = $"Error adding hotel: {ex.Message}" });
        }
    }

    /// Get database statistics
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        try
        {
            var stats = new
            {
                countries = await _context.Countries.CountAsync(),
                cities = await _context.Cities.CountAsync(),
                attractions = await _context.Attractions.CountAsync(),
                hotels = await _context.Hotels.CountAsync(),
                blogPosts = await _context.BlogPosts.CountAsync(),
                users = await _context.Users.CountAsync()
            };

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error getting stats: {ex.Message}");
            return BadRequest(new { message = $"Error getting stats: {ex.Message}" });
        }
    }
}

// Placeholder until we import hotels from an external API
public class CreateHotelRequest
{
    public string Name { get; set; } = string.Empty;
    public int CityId { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Website { get; set; }
    public int? Stars { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}
