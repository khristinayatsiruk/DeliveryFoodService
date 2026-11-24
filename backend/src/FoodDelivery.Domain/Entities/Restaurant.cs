using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Entities;

public class Restaurant : Entity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Cuisine Cuisine { get; set; }
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public decimal Rating { get; set; }
    public int AvgDeliveryMinutes { get; set; }
    public decimal MinOrderAmount { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
    public bool IsActive { get; set; } = true;
    public string? ImageUrl { get; set; }

    public List<MenuCategory> Categories { get; set; } = new();
    public List<Dish> Dishes { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();

    public GeoPoint Location => new(Latitude, Longitude);

    public bool IsOpenAt(TimeOnly time)
    {
        if (!IsActive) return false;
        return OpensAt <= ClosesAt
            ? time >= OpensAt && time < ClosesAt
            : time >= OpensAt || time < ClosesAt;
    }

    public void RecalculateRating()
    {
        Rating = Reviews.Count == 0 ? 0 : Math.Round((decimal)Reviews.Average(r => r.Rating), 2);
    }
}
