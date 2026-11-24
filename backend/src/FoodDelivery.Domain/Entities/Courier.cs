using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Entities;

public class Courier : Entity
{
    public Guid UserId { get; set; }
    public VehicleType Vehicle { get; set; }
    public bool IsAvailable { get; set; } = true;
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }

    public User? User { get; set; }
    public List<Order> Orders { get; set; } = new();
}
