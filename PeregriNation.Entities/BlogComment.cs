namespace PeregriNation.Entities;

public class BlogComment
{
    public int Id { get; set; }
    public int BlogPostId { get; set; }
    public string? UserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public BlogPost? BlogPost { get; set; }
}
