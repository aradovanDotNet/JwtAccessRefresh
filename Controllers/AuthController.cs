using JwtAccessRefresh.DTOs;
using JwtAccessRefresh.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JwtAccessRefresh.Controllers;

/// <summary>
/// Handles authentication: login, token refresh, and logout.
/// Mirrors Spring Boot's AuthController at /auth/api/v1/*.
/// </summary>
[ApiController]
[Route("auth/api/v1")]
public class AuthController : ControllerBase
{
    private readonly UserService _userService;
    private readonly JwtService _jwtService;
    private readonly RefreshTokenService _refreshTokenService;

    public AuthController(
        UserService userService,
        JwtService jwtService,
        RefreshTokenService refreshTokenService)
    {
        _userService = userService;
        _jwtService = jwtService;
        _refreshTokenService = refreshTokenService;
    }

    /// <summary>
    /// POST /auth/api/v1/login
    /// Validates credentials and returns a new access token + refresh token.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult Login([FromBody] AuthRequestDto request)
    {
        if (!_userService.ValidateCredentials(request.Username, request.Password))
            return Unauthorized(new { message = "Invalid username or password." });

        var accessToken = _jwtService.GenerateToken(request.Username);
        var refreshToken = _refreshTokenService.CreateRefreshToken(request.Username);

        return Ok(new JwtResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.Token
        });
    }

    /// <summary>
    /// POST /auth/api/v1/refreshToken
    /// Validates the refresh token and issues a new access token.
    /// The refresh token itself is reused until it expires.
    /// </summary>
    [HttpPost("refreshToken")]
    [AllowAnonymous]
    public IActionResult RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        var storedToken = _refreshTokenService.FindByToken(request.RefreshToken);
        if (storedToken is null)
            return NotFound(new { message = "Refresh token not found." });

        try
        {
            _refreshTokenService.VerifyExpiration(storedToken);
        }
        catch (InvalidOperationException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }

        var newAccessToken = _jwtService.GenerateToken(storedToken.Username);

        return Ok(new JwtResponseDto
        {
            AccessToken = newAccessToken,
            RefreshToken = storedToken.Token   // return same refresh token
        });
    }

    /// <summary>
    /// POST /auth/api/v1/logout
    /// Deletes the refresh token for the authenticated user, effectively logging them out.
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout()
    {
        var username = User.Identity?.Name;
        if (username is not null)
            _refreshTokenService.DeleteByUsername(username);

        Console.WriteLine("Logout...");
        return Ok(new { message = "Logged out successfully." });
    }
}
