using Microsoft.Extensions.Logging;

namespace PeregriNation.Business;

public interface IWeatherService
{
    Task<WeatherData?> GetWeatherByCoordsAsync(double latitude, double longitude);
    Task<WeatherData?> GetWeatherByCityNameAsync(string cityName);
}

public class WeatherData
{
    public double Temperature { get; set; }
    public string? Description { get; set; }
    public double Humidity { get; set; }
    public double WindSpeed { get; set; }
    public DateTime LastUpdated { get; set; }
}

public class OpenMeteoWeatherService : IWeatherService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenMeteoWeatherService> _logger;
    private const string BaseUrl = "https://api.open-meteo.com/v1";

    public OpenMeteoWeatherService(HttpClient httpClient, ILogger<OpenMeteoWeatherService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<WeatherData?> GetWeatherByCoordsAsync(double latitude, double longitude)
    {
        try
        {
            var url = $"{BaseUrl}/forecast?latitude={latitude}&longitude={longitude}&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m&temperature_unit=celsius";

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Open-Meteo API returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = System.Text.Json.JsonDocument.Parse(json);
            var current = data.RootElement.GetProperty("current");

            return new WeatherData
            {
                Temperature = current.GetProperty("temperature_2m").GetDouble(),
                Humidity = current.GetProperty("relative_humidity_2m").GetDouble(),
                WindSpeed = current.GetProperty("wind_speed_10m").GetDouble(),
                Description = GetWeatherDescription(current.GetProperty("weather_code").GetInt32()),
                LastUpdated = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching weather: {ex.Message}");
            return null;
        }
    }

    public async Task<WeatherData?> GetWeatherByCityNameAsync(string cityName)
    {
        try
        {
            // First, geocode the city name
            var geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(cityName)}&count=1&language=en&format=json";

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var geoResponse = await _httpClient.GetAsync(geoUrl, cts.Token);

            if (!geoResponse.IsSuccessStatusCode)
                return null;

            var geoJson = await geoResponse.Content.ReadAsStringAsync();
            var geoData = System.Text.Json.JsonDocument.Parse(geoJson);

            if (!geoData.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
                return null;

            var firstResult = results[0];
            var latitude = firstResult.GetProperty("latitude").GetDouble();
            var longitude = firstResult.GetProperty("longitude").GetDouble();

            return await GetWeatherByCoordsAsync(latitude, longitude);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching weather by city name: {ex.Message}");
            return null;
        }
    }

    private string GetWeatherDescription(int code)
    {
        return code switch
        {
            0 => "Clear sky",
            1 or 2 => "Partly cloudy",
            3 => "Overcast",
            45 or 48 => "Foggy",
            51 or 53 or 55 => "Drizzle",
            61 or 63 or 65 => "Rain",
            71 or 73 or 75 => "Snow",
            80 or 81 or 82 => "Rain showers",
            85 or 86 => "Snow showers",
            95 or 96 or 99 => "Thunderstorm",
            _ => "Unknown"
        };
    }
}
