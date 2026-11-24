using FoodDelivery.Domain.Common;

namespace FoodDelivery.Domain.Entities;

public class Dish : Entity
{
    public Guid RestaurantId { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int? WeightGrams { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsAvailable { get; set; } = true;

    public Restaurant? Restaurant { get; set; }
    public MenuCategory? Category { get; set; }
}
