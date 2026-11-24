using FoodDelivery.Domain.Common;

namespace FoodDelivery.Domain.Entities;

public class OrderItem : Entity
{
    public Guid OrderId { get; set; }
    public Guid DishId { get; set; }
    public string DishName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    public Order? Order { get; set; }

    public decimal Total => UnitPrice * Quantity;
}
