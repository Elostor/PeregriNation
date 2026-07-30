using Microsoft.Extensions.Logging;
using PeregriNation.Entities;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PeregriNation.Business;

public interface ICountryService
{
    Task<Country?> GetCountryByCurrencyAsync(string currency);
    Task<Country?> GetCountryByNameAsync(string countryName);
    Task<List<Country>?> GetAllCountriesAsync();
    Task<Country?> GetCountryByAlpha2CodeAsync(string alpha2Code);
    Task<City?> GetCityByNameAsync (string cityName, string countryAlpha2Code);
    Task<List<City>?> GetAllCountryCitiesAsync(string countryAlpha2Code); 

}

public class CountryService : ICountryService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CountryService> _logger;
    private const string baseUrl = "https://countries.dev";
    private const string countryInfo = "fields=name%2Calpha2Code%2Ccapital%2Cregion%2Csubregion%2Carea%2Ctimezones%2Cpopulation%2Clanguages%2Ccurrencies%2Cflag";

    public CountryService(HttpClient httpClient, ILogger<CountryService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<List<Country>?> GetAllCountriesAsync()
    {
        try
        {
            var url = $"{baseUrl}/countries?fields=&sort=name";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Rest Countries API returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var countries = JsonSerializer.Deserialize<List<Country>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                WriteIndented = true
            }) ?? new List<Country>();

            /*
            var data = JsonDocument.Parse(json);
            var countries = new List<Country>();

            foreach (var element in data.RootElement.EnumerateArray())
            {
                var country = ParseCountry(element);
                if (country != null)
                    countries.Add(country);
            }
            */

            return countries;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching all countries: {ex.Message}");
            return null;
        }
    }

    public async Task<Country?> GetCountryByCurrencyAsync(string currency)
    {
        try
        {
            var url = $"{baseUrl}/currency/{Uri.EscapeDataString(currency)}?{countryInfo}";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Rest Countries API returned {response.StatusCode} for currency {currency}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var country = JsonSerializer.Deserialize<Country>(json);

            /*
            var data = JsonDocument.Parse(json);
            var array = data.RootElement;

            if (array.GetArrayLength() > 0)
            {
                return ParseCountry(array[0]);
            }
            */

            return country;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching country by currency: {ex.Message}");
            return null;
        }
    }

    public async Task<Country?> GetCountryByAlpha2CodeAsync(string alpha2Code)
    {
        try
        {
            var url = $"{baseUrl}/alpha/{Uri.EscapeDataString(alpha2Code)}?{countryInfo}";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Rest Countries API returned {response.StatusCode} for alpha2 code {alpha2Code}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var country = JsonSerializer.Deserialize<Country>(json);

            /*
            var data = JsonDocument.Parse(json);
            var array = data.RootElement;

            if (array.GetArrayLength() > 0)
            {
                return ParseCountry(array[0]);
            }
            */

            return country;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching country by alpha2code: {ex.Message}");
            return null;
        }
    }

    public async Task<Country?> GetCountryByNameAsync(string countryName)
    {
        try
        {
            var url = $"{baseUrl}/name/{Uri.EscapeDataString(countryName)}";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Countries API returned {response.StatusCode} for country {countryName}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var country = JsonSerializer.Deserialize<Country>(json);

            /*
            var data = JsonDocument.Parse(json);
            var array = data.RootElement;

            if (array.GetArrayLength() > 0)
            {
                return ParseCountry(array[0]);
            }
            */

            return country;
        }
        catch (Exception ex) 
        {
            _logger.LogError($"Error fetching country info: {ex.Message}");
            return null;
        }
    }
    
    public async Task<City?> GetCityByNameAsync (string cityName, string countryAlpha2Code)
    {
        try
        {
            var url = $"{baseUrl}/cities?q={cityName}&country={countryAlpha2Code}&limit=1";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);
            _logger.LogWarning($"returned url {url}");

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Rest Countries API GetCityByNameAsync returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var city = JsonSerializer.Deserialize<List<City>>(json) ?? new List<City>();

            return city[0];
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching single city: {ex.Message}");
            return null;
        }
    }

    public async Task<List<City>?> GetAllCountryCitiesAsync (string countryAlpha2Code)
    {
        try
        {
            var url = $"{baseUrl}/cities?q=&country={countryAlpha2Code}&limit=300";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Rest Countries API GetAllCountryCitiesAsync returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var cities = JsonSerializer.Deserialize<List<City>>(json) ?? new List<City>();

            /*
            var data = JsonDocument.Parse(json);
            var cities = new List<City>();

            foreach (var element in data.RootElement.EnumerateArray())
            {
                var city = ParseCity(element);
                
                // TODO add wikipedia description and image url here.

                if (city != null)
                    cities.Add(city);
            }
            */

            return cities;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching all cities: {ex.Message}");
            return null;
        }
    }

    /// Manual Parsing, some shit doesn't work
    /*private City? ParseCity(JsonElement element)
    {
        try
        {
            var city = new City();

            if (element.TryGetProperty("geonameId", out var geoId))
                city.GeonameId = geoId.GetInt32();

            if (element.TryGetProperty("name", out var name))
                city.Name = name.GetString() ?? "";
            
            if (element.TryGetProperty("countryCode", out var countryAlpha2Code))
                city.CountryAlpha2Code = countryAlpha2Code.GetString();

            if (element.TryGetProperty("latitude", out var latitude))
                city.Latitude = latitude.GetDouble();

            if (element.TryGetProperty("longitude", out var longitude))
                city.Longitude = longitude.GetDouble();

            if (element.TryGetProperty("timezone", out var timezone))
                city.Timezone = timezone.GetString();

            if (element.TryGetProperty("featureCode", out var featureCode))
                city.FeatureCode = featureCode.GetString();

            if (element.TryGetProperty("description", out var description))
                city.Description = description.GetString();

            if (element.TryGetProperty("imageUrl", out var imageUrl))
                city.ImageUrl = imageUrl.GetString();

            return city;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error parsing city: {ex.Message}");
            return null;
        }
    }
    private Country? ParseCountry(JsonElement element)
    {
        try
        {
            var country = new Country();

            if (element.TryGetProperty("name", out var name))
                country.Name = name.GetString() ?? "";

            if (element.TryGetProperty("capital", out var capital) && capital.GetArrayLength() > 0)
                country.Capital = capital[0].GetString();

            if (element.TryGetProperty("alpha2Code", out var alpha2Code))
                country.Alpha2Code = alpha2Code.GetString() ?? "";

            if (element.TryGetProperty("region", out var region))
                country.Region = region.GetString();

            if (element.TryGetProperty("subregion", out var subregion))
                country.Subregion = subregion.GetString();

            if (element.TryGetProperty("area", out var area))
                country.Area = area.GetDouble();

            if (element.TryGetProperty("timezones", out var timezones))
            {
                country.Timezones = new List<string>();
                foreach (var timezone in timezones.EnumerateObject())
                {
                    country.Timezones.Add(timezone.Value.GetString() ?? timezone.Name);
                }
            }

            if (element.TryGetProperty("population", out var population))
                country.Population = population.GetInt64();

            if (element.TryGetProperty("languages", out var langs))
            {
                country.Languages = new List<string>();
                foreach (var lang in langs.EnumerateObject())
                {
                    country.Languages.Add(lang.Value.GetString() ?? lang.Name);
                }
            }

            if (element.TryGetProperty("currencies", out var currencies) && currencies.ValueKind == JsonValueKind.Array)
            {
                country.Currencies = currencies
                    .EnumerateArray()
                    .Where(c => c.TryGetProperty("name", out _))
                    .Select(c => c.GetProperty("name").GetString() ?? "")
                    .ToList();
            }

            if (element.TryGetProperty("flag", out var flag))
                country.Flag = flag.GetString();

            // Usually the api call returns a list with two flag urls; one is a .png file and the other is a .svg file.
            if (element.TryGetProperty("flags", out var flags))
            {
                country.Flags = new List<string>();
                foreach (var flagUrl in flags.EnumerateObject())
                {
                    country.Flags.Add(flagUrl.Value.GetString() ?? flagUrl.Name);
                }
            }
            
            // Usually the api call returns a list with two map urls; one is using GoogleMaps, the other is using OpenStreetMap.
            if (element.TryGetProperty("maps", out var maps))
            {
                country.Flags = new List<string>();
                foreach (var flagUrl in flags.EnumerateObject())
                {
                    country.Flags.Add(flagUrl.Value.GetString() ?? flagUrl.Name);
                }
            }

            return country;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error parsing country: {ex.Message}");
            return null;
        }
    }*/
}
