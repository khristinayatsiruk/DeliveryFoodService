using FoodDelivery.Domain.Common;

namespace FoodDelivery.Domain.Entities;

public class Address : Entity
{
    public Guid UserId { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool IsDefault { get; set; }

    public User? User { get; set; }

    public GeoPoint Location => new(Latitude, Longitude);
}
