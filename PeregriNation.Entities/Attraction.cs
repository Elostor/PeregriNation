using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PeregriNation.Entities;


// Attraction places which are connected to cities
public class Attraction
{
    [Key]
    [JsonIgnore]
    public int Id { get; set; }
    [JsonIgnore]
    public int CityId { get; set; }
    [JsonPropertyName("xid")]
    public string? XId { get; set; }
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    [JsonPropertyName("kinds")]
    public string? Kinds { get; set; }
    public string? Type { get; set; }
    [JsonPropertyName("point")]
    public List<double>? Point { get; set; }
    [JsonIgnore]
    private double? _latitude, _longitude;
    [JsonIgnore]
    public double? Latitude
    {
        get => _latitude ?? (Point != null && Point.Count > 0 ? Point[0] : null);
        set => _latitude = value;
    }
    [JsonIgnore]
    public double? Longitude
    {
        get => _longitude ?? (Point != null && Point.Count > 1 ? Point[1] : null);
        set => _longitude = value;
    }
    public string? ImageUrl { get; set; }
    public string? Address { get; set; }
    [JsonPropertyName("rate")]
    public string? Rate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public City? City { get; set; }
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
}
