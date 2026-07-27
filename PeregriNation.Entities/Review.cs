namespace PeregriNation.Entities;

public class Review
{
    public int Id { get; set; }
    public int? AttractionId { get; set; }
    public int? HotelId { get; set; }
    public string? UserId { get; set; }
    public int Rating { get; set; } // 1-5
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public Attraction? Attraction { get; set; }
    public Hotel? Hotel { get; set; }
}
