using FoodDelivery.Domain.Common;

namespace FoodDelivery.Domain.Entities;

public class Review : Entity
{
    public Guid UserId { get; set; }
    public Guid RestaurantId { get; set; }
    public Guid OrderId { get; set; }
    public int Rating { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
    public Restaurant? Restaurant { get; set; }
    public Order? Order { get; set; }
}
