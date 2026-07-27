using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PeregriNation.Entities;

public class City
{
    [Key]
    [JsonIgnore]
    public int Id { get; set; }
    [JsonIgnore]
    public int CountryId { get; set; }
    [JsonPropertyName("geonameId")]
    public int? GeonameId { get; set; }
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    [JsonPropertyName("countryCode")]
    public string? CountryAlpha2Code { get; set; }
    [JsonPropertyName("latitude")]
    public double? Latitude { get; set; }
    [JsonPropertyName("longitude")]
    public double? Longitude { get; set; }
    [JsonPropertyName("population")]
    public int? Population { get; set; }
    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }
    [JsonPropertyName("featureCode")]
    public string? FeatureCode { get; set; }
    [JsonIgnore]
    public string? Description { get; set; }
    [JsonIgnore]
    public string? ImageUrl { get; set; }
    [JsonIgnore]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [JsonIgnore]
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    [JsonIgnore]
    public Country? Country { get; set; }
    [JsonIgnore]
    public ICollection<Attraction> Attractions { get; set; } = new List<Attraction>();
    [JsonIgnore]
    public ICollection<Hotel> Hotels { get; set; } = new List<Hotel>();
}
