using Microsoft.AspNetCore.Identity;

namespace PeregriNation.Entities;

public class UserMessage
{
    public int Id { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public IdentityUser? Sender { get; set; }

    public string ReceiverId { get; set; } = string.Empty;
    public IdentityUser? Receiver { get; set; }

    public string Subject { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}
