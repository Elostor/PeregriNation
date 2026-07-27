using Microsoft.AspNetCore.Authorization;
using PeregriNation.Entities;
using Microsoft.AspNetCore.Mvc;
using PeregriNation.Business;
using System.Security.Claims;
using Microsoft.Extensions.Logging;

namespace PeregriNation.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }


    /// Register a new user
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<RegisterResponse>> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var response = await _authService.RegisterAsync(request);

        if (!response.Success)
            return BadRequest(response);

        return CreatedAtAction(nameof(Register), response);
    }

    /// Login with email and password
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var response = await _authService.LoginAsync(request);

        if (!response.Success)
            return Unauthorized(response);

        return Ok(response);
    }

    /// Refresh access token using refresh token
    [HttpPost("refresh-token")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var response = await _authService.RefreshTokenAsync(request);

        if (!response.Success)
            return Unauthorized(response);

        return Ok(response);
    }

    /// Logout (revoke refresh token)
    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var result = await _authService.LogoutAsync(userId, request.RefreshToken);

        if (!result)
            return BadRequest(new { message = "Logout failed." });

        return Ok(new { message = "Logged out successfully." });
    }

    /// Get current logged-in user profile
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> GetCurrentUser()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = User.FindFirst(ClaimTypes.Email)?.Value;
        var fullName = User.FindFirst("FullName")?.Value;
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var user = new UserDto
        {
            Id = userId,
            Email = email ?? string.Empty,
            FullName = fullName ?? string.Empty,
            Roles = roles
        };

        return Ok(user);
    }
}
