using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Entities;

public class BonusTransaction : Entity
{
    public Guid UserId { get; set; }
    public Guid? OrderId { get; set; }
    public decimal Amount { get; set; }
    public BonusTransactionType Type { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
    public Order? Order { get; set; }
}
