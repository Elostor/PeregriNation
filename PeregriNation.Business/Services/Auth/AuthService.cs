using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PeregriNation.DataAccess;
using PeregriNation.Entities;
using Microsoft.Extensions.Logging;

namespace PeregriNation.Business;

public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(RegisterRequest request);
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request);
    Task<bool> LogoutAsync(string userId, string refreshToken);
}

public class AuthService : IAuthService
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ITokenService _tokenService;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ITokenService tokenService,
        ApplicationDbContext context,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _tokenService = tokenService;
        _context = context;
        _logger = logger;
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return new RegisterResponse { Success = false, Message = "Email and password are required." };

            // Check if user already exists
            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
                return new RegisterResponse { Success = false, Message = "User with this email already exists." };

            // Create new user
            var user = new IdentityUser
            {
                Email = request.Email,
                UserName = request.Email,
            };

            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning($"Registration failed for {request.Email}: {errors}");
                return new RegisterResponse { Success = false, Message = $"Registration failed: {errors}" };
            }

            // Assign "User" role
            if (!await _roleManager.RoleExistsAsync("User"))
                await _roleManager.CreateAsync(new IdentityRole("User"));

            await _userManager.AddToRoleAsync(user, "User");

            _logger.LogInformation($"User registered successfully: {request.Email}");

            return new RegisterResponse
            {
                Success = true,
                Message = "Registration successful. Please login.",
                UserId = user.Id
            };
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error during registration: {ex.Message}");
            return new RegisterResponse { Success = false, Message = "An error occurred during registration." };
        }
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return new LoginResponse { Success = false, Message = "Email and password are required." };

            // Find user by email
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                _logger.LogWarning($"Login failed: User not found for email {request.Email}");
                return new LoginResponse { Success = false, Message = "Invalid email or password." };
            }

            // Check password
            var isPasswordValid = await _userManager.CheckPasswordAsync(user, request.Password);
            if (!isPasswordValid)
            {
                _logger.LogWarning($"Login failed: Invalid password for {request.Email}");
                return new LoginResponse { Success = false, Message = "Invalid email or password." };
            }

            // Get user roles
            var roles = await _userManager.GetRolesAsync(user);

            // Generate tokens
            var accessToken = _tokenService.GenerateAccessToken(user, roles.ToList());
            var refreshToken = _tokenService.GenerateRefreshToken();

            // Save refresh token to database
            var refreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshToken,
                ExpiryDate = DateTime.UtcNow.AddDays(7), // 7 days
                IsRevoked = false
            };

            _context.RefreshTokens.Add(refreshTokenEntity);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"User logged in successfully: {request.Email}");

            return new LoginResponse
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                Message = "Login successful.",
                User = new UserDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.UserName ?? string.Empty,
                    Roles = roles.ToList()
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error during login: {ex.Message}");
            return new LoginResponse { Success = false, Message = "An error occurred during login." };
        }
    }

    public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return new LoginResponse { Success = false, Message = "Refresh token is required." };

            // Find refresh token in database
            var refreshToken = await _context.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken && !rt.IsRevoked);

            if (refreshToken == null || refreshToken.ExpiryDate < DateTime.UtcNow)
            {
                _logger.LogWarning("Refresh token is invalid or expired.");
                return new LoginResponse { Success = false, Message = "Refresh token is invalid or expired." };
            }

            // Get user
            var user = await _userManager.FindByIdAsync(refreshToken.UserId);
            if (user == null)
                return new LoginResponse { Success = false, Message = "User not found." };

            // Get roles
            var roles = await _userManager.GetRolesAsync(user);

            // Generate new access token
            var newAccessToken = _tokenService.GenerateAccessToken(user, roles.ToList());

            return new LoginResponse
            {
                Success = true,
                AccessToken = newAccessToken,
                RefreshToken = request.RefreshToken, // Return the same refresh token
                Message = "Token refreshed successfully.",
                User = new UserDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.UserName ?? string.Empty,
                    Roles = roles.ToList()
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error during token refresh: {ex.Message}");
            return new LoginResponse { Success = false, Message = "An error occurred during token refresh." };
        }
    }

    public async Task<bool> LogoutAsync(string userId, string refreshToken)
    {
        try
        {
            // Revoke refresh token
            var token = await _context.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.UserId == userId && rt.Token == refreshToken);

            if (token != null)
            {
                token.IsRevoked = true;
                _context.RefreshTokens.Update(token);
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation($"User logged out: {userId}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error during logout: {ex.Message}");
            return false;
        }
    }
}
