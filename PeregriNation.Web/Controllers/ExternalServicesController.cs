using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using PeregriNation.Business;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class ExternalServicesController : ControllerBase
{
    private readonly IWeatherService _weatherService;
    private readonly ICurrencyService _currencyService;
    private readonly ICountryService _countryService;
    private readonly ILogger<ExternalServicesController> _logger;

    public ExternalServicesController(
        IWeatherService weatherService,
        ICurrencyService currencyService,
        ICountryService countryService,
        ILogger<ExternalServicesController> logger)
    {
        _weatherService = weatherService;
        _currencyService = currencyService;
        _countryService = countryService;
        _logger = logger;
    }

    // Weather Endpoints
    [HttpGet("weather/coords")]
    public async Task<ActionResult> GetWeatherByCoords([FromQuery] double latitude, [FromQuery] double longitude)
    {
        var weather = await _weatherService.GetWeatherByCoordsAsync(latitude, longitude);
        if (weather == null)
            return BadRequest("Unable to fetch weather data");

        return Ok(weather);
    }

    [HttpGet("weather/city")]
    public async Task<ActionResult> GetWeatherByCity([FromQuery] string cityName)
    {
        if (string.IsNullOrWhiteSpace(cityName))
            return BadRequest("City name is required");

        var weather = await _weatherService.GetWeatherByCityNameAsync(cityName);
        if (weather == null)
            return BadRequest("Unable to fetch weather data for this city");

        return Ok(weather);
    }

    // Currency Endpoints
    [HttpGet("currency/convert")]
    public async Task<ActionResult> ConvertCurrency(
        [FromQuery] string from,
        [FromQuery] string to,
        [FromQuery] decimal amount)
    {
        if (amount <= 0)
            return BadRequest("Amount must be greater than 0");

        var result = await _currencyService.ConvertAsync(from, to, amount);
        if (result == null)
            return BadRequest($"Unable to convert {from} to {to}");

        return Ok(result);
    }

    [HttpGet("currency/rates")]
    public async Task<ActionResult> GetExchangeRates([FromQuery] string baseCurrency = "EUR")
    {
        var rates = await _currencyService.GetRatesAsync(baseCurrency);
        if (rates == null)
            return BadRequest($"Unable to fetch rates for {baseCurrency}");

        return Ok(new
        {
            baseCurrency,
            rates
        });
    }

    // Country Endpoints
    [HttpGet("country/name")]
    public async Task<ActionResult> GetCountryByName([FromQuery] string countryName)
    {
        if (string.IsNullOrWhiteSpace(countryName))
            return BadRequest("Country name is required");

        var country = await _countryService.GetCountryByNameAsync(countryName);
        if (country == null)
            return NotFound($"Country '{countryName}' not found");

        return Ok(country);
    }

    [HttpGet("country/currency")]
    public async Task<ActionResult> GetCountryByCurrency([FromQuery] string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
            return BadRequest("Currency code is required");

        var country = await _countryService.GetCountryByCurrencyAsync(currency);
        if (country == null)
            return NotFound($"Country with currency '{currency}' not found");

        return Ok(country);
    }

    [HttpGet("countries/all")]
    public async Task<ActionResult> GetAllCountries()
    {
        var countries = await _countryService.GetAllCountriesAsync();
        if (countries == null || countries.Count == 0)
            return BadRequest("Unable to fetch countries");

        return Ok(countries);
    }
}
