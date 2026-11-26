using System.ComponentModel.DataAnnotations;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Users;

public sealed record UserDto(
    Guid Id,
    string Email,
    string FullName,
    string? Phone,
    string Role,
    string LoyaltyCard,
    decimal BonusBalance,
    DateTime CreatedAt)
{
    public static UserDto From(User user) => new(
        user.Id,
        user.Email,
        user.FullName,
        user.Phone,
        user.Role.ToString(),
        user.LoyaltyCard.ToString(),
        user.BonusBalance,
        user.CreatedAt);
}

public sealed record UpdateProfileRequest(
    [Required, StringLength(200, MinimumLength = 2)] string FullName,
    [Phone, StringLength(32)] string? Phone);

public sealed record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, StringLength(100, MinimumLength = 8)] string NewPassword);

public sealed record AddressDto(
    Guid Id,
    string Label,
    string Street,
    string City,
    double Latitude,
    double Longitude,
    bool IsDefault)
{
    public static AddressDto From(Address address) => new(
        address.Id,
        address.Label,
        address.Street,
        address.City,
        address.Latitude,
        address.Longitude,
        address.IsDefault);
}

public sealed record AddressRequest(
    [Required, StringLength(64)] string Label,
    [Required, StringLength(256)] string Street,
    [Required, StringLength(128)] string City,
    [Range(-90, 90)] double Latitude,
    [Range(-180, 180)] double Longitude,
    bool IsDefault);
