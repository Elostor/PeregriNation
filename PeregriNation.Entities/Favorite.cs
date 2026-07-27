namespace PeregriNation.Entities;

public class Favorite
{
    public int Id { get; set; }
    public string? UserId { get; set; }
    public int? AttractionId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Attraction? Attraction { get; set; }
}
