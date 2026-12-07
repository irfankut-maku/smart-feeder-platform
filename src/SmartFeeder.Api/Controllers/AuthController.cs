using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using SmartFeeder.Api.Auth;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Domain.Entities;
using SmartFeeder.Infrastructure.Persistence;

namespace SmartFeeder.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, TokenService tokens, IPasswordHasher<User> hasher) : ControllerBase
{
    /// <summary>
    /// İlk kullanıcı herkese açık kayıt olur (ilk kurulum). Sonraki kullanıcıları
    /// yalnızca giriş yapmış bir kullanıcı ekleyebilir; böylece dışarıdan kayıt kapanır.
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        if (await db.Users.AnyAsync() && User.Identity?.IsAuthenticated != true)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { error = "Yeni kullanıcıyı yalnızca giriş yapmış bir kullanıcı ekleyebilir." });

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { error = "Bu e-posta zaten kayıtlı." });

        var user = new User { Email = email, DisplayName = request.DisplayName.Trim() };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return CreateResponse(user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Hangisinin yanlış olduğunu söylemiyoruz: e-posta tahminini zorlaştırır.
        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Unauthorized(new { error = "E-posta veya şifre hatalı." });

        return CreateResponse(user);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me()
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)) return Unauthorized();

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        return user is null ? Unauthorized() : new UserResponse(user.Id, user.Email, user.DisplayName);
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAt) = tokens.Create(user);
        return new AuthResponse(token, expiresAt, new UserResponse(user.Id, user.Email, user.DisplayName));
    }
}
