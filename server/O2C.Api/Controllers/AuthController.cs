using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Api.Helpers;
using O2C.Core.Dtos;
using O2C.Core.Dtos.Auth;
using O2C.Core.Entities;
using O2C.Core.Enums;
using O2C.Core.Interfaces;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;

    public AuthController(AppDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);

        if (user == null)
            return Unauthorized(new ApiError("Invalid email or password."));

        if (user.IsLocked)
            return Unauthorized(new ApiError("Account is locked. Contact support."));

        if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
        {
            // track failed attempts; lock after 5
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
                user.IsLocked = true;

            await _db.SaveChangesAsync();
            return Unauthorized(new ApiError("Invalid email or password."));
        }

        // successful login — reset counter
        user.FailedLoginAttempts = 0;
        await _db.SaveChangesAsync();

        var token = _tokens.GenerateToken(user);
        return Ok(new AuthResponse(token, user.Email, user.FullName, user.Role));
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (await _db.Users.AnyAsync(u => u.Email == req.Email))
            return Conflict(new ApiError("An account with this email already exists."));

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Email = req.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            FullName = req.FullName,
            Role = UserRole.Customer
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var token = _tokens.GenerateToken(user);
        return Ok(new AuthResponse(token, user.Email, user.FullName, user.Role));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = User.GetUserId();
        var user = await _db.Users.FindAsync(userId);
        if (user == null)
            return NotFound(new ApiError("User not found."));

        return Ok(new UserProfile(user.Id, user.Email, user.FullName, user.Role));
    }
}
