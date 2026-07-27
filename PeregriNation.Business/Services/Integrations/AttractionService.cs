using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using PeregriNation.Entities;

namespace PeregriNation.Business;


/// Service for fetching attractions from OpenTripMap API
public interface IAttractionService
{
    Task<List<Attraction>?> GetAttractionsByCityAsync(double? latitude, double? longitude, int limit = 50);
    Task<Attraction?> GetAttractionDetailsAsync(string xid);
}

public class OpenTripMapAttractionService : IAttractionService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenTripMapAttractionService> _logger;
    private const string BaseUrl = "https://api.opentripmap.com/0.1/en";
    private readonly string _apiKey;

    public OpenTripMapAttractionService(HttpClient httpClient, ILogger<OpenTripMapAttractionService> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _apiKey = configuration["ExternalApis:OpenTripMap:ApiKey"] ?? "";
    }

    /// Get attractions by coordinates (city latitude/longitude)
    public async Task<List<Attraction>?> GetAttractionsByCityAsync(double? latitude, double? longitude, int limit = 50)
    {
        try
        {
            if (string.IsNullOrEmpty(_apiKey))
            {
                _logger.LogWarning("OpenTripMap API key not configured");
                return null;
            }

            if (latitude == null || longitude == null)
            {
                _logger.LogWarning("Latitude or Longitude is null");
                return null;
            }

            // Build search parameters - search radius in meters (default 5km)
            var radius = 5000; // 5 km
            var url = $"{BaseUrl}/places/en/radius?lon={longitude}&lat={latitude}&radius={radius}&limit={limit}&apikey={_apiKey}";

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"OpenTripMap API returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonDocument.Parse(json);
            var attractions = new List<Attraction>();

            foreach (var element in data.RootElement.GetProperty("features").EnumerateArray())
            {
                var attraction = ParseAttraction(element);
                if (attraction != null)
                    attractions.Add(attraction);
            }

            _logger.LogInformation($"Found {attractions.Count} attractions at coordinates ({latitude}, {longitude})");
            return attractions;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching attractions from OpenTripMap: {ex.Message}");
            return null;
        }
    }

    /// Get detailed information for a specific attraction
    public async Task<Attraction?> GetAttractionDetailsAsync(string xid)
    {
        try
        {
            if (string.IsNullOrEmpty(_apiKey))
                return null;

            var url = $"{BaseUrl}/en/places/xid/{xid}?apikey={_apiKey}";

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"OpenTripMap API returned {response.StatusCode} for xid {xid}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonDocument.Parse(json);

            return ParseAttractionDetails(data.RootElement);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching attraction details: {ex.Message}");
            return null;
        }
    }

    private Attraction? ParseAttraction(JsonElement element)
    {
        try
        {
            var coordinates = element.GetProperty("point");

            var xid = element.TryGetProperty("xid", out var xidVal) ? xidVal.GetString() : "";
            var name = element.TryGetProperty("name", out var nameVal) ? nameVal.GetString() : "Unknown";
            var kind = element.TryGetProperty("kind", out var kindsVal) ? kindsVal.GetString() : "";
            var osmUrl = element.TryGetProperty("osm", out var osmUrlVal) ? osmUrlVal.GetString() : "";
            var wikidata = element.TryGetProperty("wikidata", out var wikidataVal) ? wikidataVal.GetString() : "";

            double longitude = coordinates[0].GetDouble();
            double latitude = coordinates[1].GetDouble();

            // Get rate if available
            /*int rating = 0;
            if (element.TryGetProperty("rate", out var rateVal) && rateVal.ValueKind == JsonValueKind.String)
            {
                if (int.TryParse(rateVal.GetString(), out int rateInt))
                    rating = rateInt;
            }*/

            var attraction = new Attraction
            {
                Name = name ?? "Unknown Attraction",
                Description = $"Type: {kind}. OpenStreetMap: {osmUrl}",
                Latitude = latitude,
                Longitude = longitude,
                ImageUrl = $"https://maps.geoapify.com/v1/staticmap?style=osm-bright&width=400&height=300&center=lonlat:{longitude},{latitude}&zoom=15",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            return attraction;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error parsing attraction: {ex.Message}");
            return null;
        }
    }

    private Attraction? ParseAttractionDetails(JsonElement element)
    {
        try
        {
            var name = element.TryGetProperty("name", out var nameVal) ? nameVal.GetString() : "Unknown";
            var description = element.TryGetProperty("wikipedia_extracts", out var infoVal) && infoVal.TryGetProperty("description", out var descVal) ? descVal.GetString() : "";
            var point = element.TryGetProperty("point", out var pointVal) ? pointVal : default;
            var rate = element.TryGetProperty("rate", out var rateVal) ? rateVal.GetString() : "0";


            double latitude = 0, longitude = 0;
            if (point.TryGetProperty("lat", out var latVal))
                latitude = latVal.GetDouble();
            if (point.TryGetProperty("lon", out var lonVal))
                longitude = lonVal.GetDouble();

            var imageUrl = element.TryGetProperty("image", out var imageVal) ? imageVal.GetString() : "";
            

            var attraction = new Attraction
            {
                Name = name ?? "Unknown",
                Description = description,
                Latitude = latitude,
                Longitude = longitude,
                ImageUrl = imageUrl,
                Rate = rate,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            return attraction;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error parsing attraction details: {ex.Message}");
            return null;
        }
    }
}
