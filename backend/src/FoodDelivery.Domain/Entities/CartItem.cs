using FoodDelivery.Domain.Common;

namespace FoodDelivery.Domain.Entities;

public class CartItem : Entity
{
    public Guid UserId { get; set; }
    public Guid DishId { get; set; }
    public int Quantity { get; set; }

    public User? User { get; set; }
    public Dish? Dish { get; set; }
}
