using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BlogPostsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public BlogPostsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BlogPost>>> GetBlogPosts([FromQuery] int skip = 0, [FromQuery] int take = 10)
    {
        var posts = await _context.BlogPosts
            .OrderByDescending(p => p.PublishedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

        return Ok(posts);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<BlogPost>> GetBlogPost(int id)
    {
        var post = await _context.BlogPosts
            .Include(p => p.Comments)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null)
            return NotFound();

        post.ViewCount++;
        await _context.SaveChangesAsync();

        return Ok(post);
    }

    [HttpPost]
    public async Task<ActionResult<BlogPost>> CreateBlogPost([FromBody] BlogPost post)
    {
        post.PublishedAt = DateTime.UtcNow;
        post.CreatedAt = DateTime.UtcNow;
        _context.BlogPosts.Add(post);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetBlogPost), new { id = post.Id }, post);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateBlogPost(int id, [FromBody] BlogPost post)
    {
        var existing = await _context.BlogPosts.FindAsync(id);
        if (existing == null)
            return NotFound();

        existing.Title = post.Title;
        existing.Content = post.Content;
        existing.Summary = post.Summary;
        existing.ImageUrl = post.ImageUrl;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(existing);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteBlogPost(int id)
    {
        var post = await _context.BlogPosts.FindAsync(id);
        if (post == null)
            return NotFound();

        _context.BlogPosts.Remove(post);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id}/comments")]
    public async Task<ActionResult<BlogComment>> AddComment(int id, [FromBody] BlogComment comment)
    {
        var post = await _context.BlogPosts.FindAsync(id);
        if (post == null)
            return NotFound();

        comment.BlogPostId = id;
        comment.CreatedAt = DateTime.UtcNow;
        _context.BlogComments.Add(comment);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetBlogPost), new { id = post.Id }, comment);
    }
}
