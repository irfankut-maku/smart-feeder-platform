using System.ComponentModel.DataAnnotations;

namespace SmartFeeder.Api.Contracts;

public record RegisterRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(100, MinimumLength = 2)] string DisplayName,
    [Required, StringLength(128, MinimumLength = 8)] string Password);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UserResponse(Guid Id, string Email, string DisplayName);

public record AuthResponse(string Token, DateTime ExpiresAt, UserResponse User);
