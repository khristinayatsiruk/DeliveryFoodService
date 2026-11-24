using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Entities;

public class Payment : Entity
{
    public Guid OrderId { get; set; }
    public PaymentType Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }
    public string? TransactionRef { get; set; }
    public DateTime? PaidAt { get; set; }

    public Order? Order { get; set; }
}
