using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;
using System.Security.Claims;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BlogController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public BlogController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get all blog posts
    [HttpGet]
    public async Task<ActionResult<IEnumerable<BlogPost>>> GetBlogPosts()
    {
        var posts = await _context.BlogPosts
            .Include(p => p.Comments)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
        return Ok(posts);
    }

    // Get single blog post
    [HttpGet("{id}")]
    public async Task<ActionResult<BlogPost>> GetBlogPost(int id)
    {
        var post = await _context.BlogPosts
            .Include(p => p.Comments)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null)
            return NotFound();

        return Ok(post);
    }

    // Create blog post (requires auth)
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<BlogPost>> CreateBlogPost([FromBody] CreateBlogPostRequest request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var post = new BlogPost
        {
            Title = request.Title,
            Content = request.Content,
            AuthorId = userId,
            CreatedAt = DateTime.UtcNow,
            PublishedAt = DateTime.UtcNow
        };

        _context.BlogPosts.Add(post);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetBlogPost), new { id = post.Id }, post);
    }

    // Update blog post (author only)
    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateBlogPost(int id, [FromBody] UpdateBlogPostRequest request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var post = await _context.BlogPosts.FindAsync(id);
        if (post == null)
            return NotFound();

        if (post.AuthorId != userId)
            return Forbid();

        post.Title = request.Title;
        post.Content = request.Content;
        post.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    // Delete blog post (author only)
    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteBlogPost(int id)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var post = await _context.BlogPosts.FindAsync(id);
        if (post == null)
            return NotFound();

        if (post.AuthorId != userId)
            return Forbid();

        _context.BlogPosts.Remove(post);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Add comment (requires auth)
    [HttpPost("{id}/comments")]
    [Authorize]
    public async Task<ActionResult> AddComment(int id, [FromBody] AddCommentRequest request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = User.FindFirst(ClaimTypes.Email)?.Value;
        var fullName = User.FindFirst("FullName")?.Value;

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var post = await _context.BlogPosts.FindAsync(id);
        if (post == null)
            return NotFound();

        var comment = new BlogComment
        {
            BlogPostId = id,
            Content = request.Content,
            UserId = userId,
            UserEmail = email,
            UserName = fullName ?? email ?? "Anonymous",
            CreatedAt = DateTime.UtcNow
        };

        _context.BlogComments.Add(comment);
        await _context.SaveChangesAsync();

        return Ok(comment);
    }
}

public class CreateBlogPostRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class UpdateBlogPostRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class AddCommentRequest
{
    public string Content { get; set; } = string.Empty;
}
