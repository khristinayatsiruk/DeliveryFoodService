using FoodDelivery.Domain.Common;

namespace FoodDelivery.Domain.Entities;

public class MenuCategory : Entity
{
    public Guid RestaurantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public Restaurant? Restaurant { get; set; }
    public List<Dish> Dishes { get; set; } = new();
}
