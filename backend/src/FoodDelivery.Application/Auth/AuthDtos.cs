using System.ComponentModel.DataAnnotations;
using FoodDelivery.Application.Users;

namespace FoodDelivery.Application.Auth;

public sealed record RegisterRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password,
    [Required, StringLength(200, MinimumLength = 2)] string FullName,
    [Phone, StringLength(32)] string? Phone);

public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, UserDto User);
