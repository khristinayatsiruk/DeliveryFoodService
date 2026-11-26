using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Entities;

public class User : Entity
{
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public UserRole Role { get; set; } = UserRole.Customer;
    public LoyaltyCardType LoyaltyCard { get; set; } = LoyaltyCardType.Standard;
    public decimal BonusBalance { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Address> Addresses { get; set; } = new();
    public List<FavoriteRestaurant> Favorites { get; set; } = new();
    public List<CartItem> CartItems { get; set; } = new();
    public List<Order> Orders { get; set; } = new();

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public Address AddAddress(string label, string street, string city, double latitude, double longitude, bool makeDefault)
    {
        var address = new Address
        {
            UserId = Id,
            Label = label,
            Street = street,
            City = city,
            Latitude = latitude,
            Longitude = longitude
        };
        Addresses.Add(address);

        if (makeDefault || Addresses.Count == 1)
        {
            SetDefaultAddress(address.Id);
        }

        return address;
    }

    public void SetDefaultAddress(Guid addressId)
    {
        foreach (var address in Addresses)
        {
            address.IsDefault = address.Id == addressId;
        }
    }

    public bool RemoveAddress(Guid addressId)
    {
        var address = Addresses.FirstOrDefault(a => a.Id == addressId);
        if (address is null) return false;

        Addresses.Remove(address);

        if (address.IsDefault && Addresses.Count > 0)
        {
            SetDefaultAddress(Addresses[0].Id);
        }

        return true;
    }
}
