namespace PeregriNation.Entities;

public class Hotel
{
    public int Id { get; set; }
    public int CityId { get; set; }
    public string? GeonameId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public int? Stars { get; set; }
    public string? Description { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public City? City { get; set; }
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
