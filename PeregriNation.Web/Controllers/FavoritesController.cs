using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FavoritesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public FavoritesController(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    private string? GetUserId()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirst("sub")?.Value;
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IEnumerable<Favorite>>> GetUserFavorites()
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var favorites = await _context.Favorites
            .Where(f => f.UserId == userId)
            .Include(f => f.Attraction)
            .ThenInclude(a => a!.City)
            .ToListAsync();

        return Ok(favorites);
    }

    [HttpPost("attractions/{attractionId}")]
    [Authorize]
    public async Task<ActionResult> AddFavorite(int attractionId)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var attraction = await _context.Attractions.FindAsync(attractionId);
        if (attraction == null)
            return NotFound("Attraction not found");

        var existingFavorite = await _context.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.AttractionId == attractionId);

        if (existingFavorite != null)
            return BadRequest("Already favorited");

        var favorite = new Favorite
        {
            UserId = userId,
            AttractionId = attractionId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Favorites.Add(favorite);
        await _context.SaveChangesAsync();

        return Ok(favorite);
    }

    [HttpDelete("attractions/{attractionId}")]
    [Authorize]
    public async Task<IActionResult> RemoveFavorite(int attractionId)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var favorite = await _context.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.AttractionId == attractionId);

        if (favorite == null)
            return NotFound();

        _context.Favorites.Remove(favorite);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
