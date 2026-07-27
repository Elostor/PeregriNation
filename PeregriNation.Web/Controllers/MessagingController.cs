using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;
using System.Security.Claims;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MessagingController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public MessagingController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get received messages
    [HttpGet("inbox")]
    public async Task<ActionResult<IEnumerable<UserMessage>>> GetInbox()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var messages = await _context.UserMessages
            .Where(m => m.ReceiverId == userId)
            .Include(m => m.Sender)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        return Ok(messages);
    }

    // Get sent messages
    [HttpGet("sent")]
    public async Task<ActionResult<IEnumerable<UserMessage>>> GetSent()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var messages = await _context.UserMessages
            .Where(m => m.SenderId == userId)
            .Include(m => m.Receiver)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        return Ok(messages);
    }

    // Get conversation with specific user
    [HttpGet("conversation/{userId}")]
    public async Task<ActionResult<IEnumerable<UserMessage>>> GetConversation(string userId)
    {
        var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(currentUserId))
            return Unauthorized();

        var messages = await _context.UserMessages
            .Where(m => (m.SenderId == currentUserId && m.ReceiverId == userId) ||
                        (m.SenderId == userId && m.ReceiverId == currentUserId))
            .Include(m => m.Sender)
            .Include(m => m.Receiver)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();

        return Ok(messages);
    }

    // Send message
    [HttpPost]
    public async Task<ActionResult<UserMessage>> SendMessage([FromBody] SendMessageRequest request)
    {
        var senderId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(senderId))
            return Unauthorized();

        // Check if receiver exists
        var receiver = await _context.Users.FindAsync(request.ReceiverId);
        if (receiver == null)
            return BadRequest(new { message = "Receiver not found" });

        var message = new UserMessage
        {
            SenderId = senderId,
            ReceiverId = request.ReceiverId,
            Subject = request.Subject,
            Content = request.Content,
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        };

        _context.UserMessages.Add(message);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(SendMessage), message);
    }

    // Mark message as read
    [HttpPut("{id}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var message = await _context.UserMessages.FindAsync(id);
        if (message == null)
            return NotFound();

        if (message.ReceiverId != userId)
            return Forbid();

        message.IsRead = true;
        message.ReadAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Delete message
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteMessage(int id)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var message = await _context.UserMessages.FindAsync(id);
        if (message == null)
            return NotFound();

        if (message.SenderId != userId && message.ReceiverId != userId)
            return Forbid();

        _context.UserMessages.Remove(message);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}

public class SendMessageRequest
{
    public string ReceiverId { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
