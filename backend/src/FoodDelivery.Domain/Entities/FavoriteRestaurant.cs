namespace FoodDelivery.Domain.Entities;

public class FavoriteRestaurant
{
    public Guid UserId { get; set; }
    public Guid RestaurantId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
    public Restaurant? Restaurant { get; set; }
}
