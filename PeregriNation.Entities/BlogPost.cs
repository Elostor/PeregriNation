namespace PeregriNation.Entities;

public class BlogPost
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? AuthorId { get; set; }
    public string? ImageUrl { get; set; }
    public string? Summary { get; set; }
    public int ViewCount { get; set; } = 0;
    public DateTime PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public ICollection<BlogComment> Comments { get; set; } = new List<BlogComment>();
}
