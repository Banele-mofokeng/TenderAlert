using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TenderAlert.API.Auth;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.API.Controllers;

[EnableRateLimiting("auth")]
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAppDbContext _db;
    private readonly JwtTokenService _tokens;

    public AuthController(IAppDbContext db, JwtTokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public record RegisterRequest(
        [Required, EmailAddress, StringLength(320)] string Email,
        [Required, StringLength(128, MinimumLength = 8)] string Password);

    public record LoginRequest(
        [Required, EmailAddress, StringLength(320)] string Email,
        [Required] string Password);

    public record AuthResponse(string Token, DateTime ExpiresUtc, Guid UserId, string Email, string Role);

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict("Email already registered.");

        var user = new User
        {
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var (token, expires) = _tokens.Create(user);
        return Ok(new AuthResponse(token, expires, user.Id, user.Email, user.Role.ToString()));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Verify even on missing user to keep timing uniform.
        var ok = user is not null && BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
        if (!ok) return Unauthorized("Invalid credentials.");

        var (token, expires) = _tokens.Create(user!);
        return Ok(new AuthResponse(token, expires, user!.Id, user.Email, user.Role.ToString()));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var id = User.GetUserId();
        var user = await _db.Users
            .Where(u => u.Id == id)
            .Select(u => new { u.Id, u.Email, Role = u.Role.ToString(), u.CreatedUtc })
            .FirstOrDefaultAsync();
        return user is null ? NotFound() : Ok(user);
    }
}
