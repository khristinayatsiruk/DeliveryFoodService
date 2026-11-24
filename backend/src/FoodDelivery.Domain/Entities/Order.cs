using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Entities;

public class Order : Entity
{
    public Guid CustomerId { get; set; }
    public Guid RestaurantId { get; set; }
    public Guid? CourierId { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Created;
    public DeliveryType DeliveryType { get; set; }
    public PaymentType PaymentType { get; set; }
    public string? DeliveryAddress { get; set; }
    public double? DeliveryLatitude { get; set; }
    public double? DeliveryLongitude { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Discount { get; set; }
    public decimal BonusUsed { get; set; }
    public decimal Total { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EstimatedDeliveryAt { get; set; }

    public User? Customer { get; set; }
    public Restaurant? Restaurant { get; set; }
    public Courier? Courier { get; set; }
    public Payment? Payment { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public List<OrderStatusHistory> StatusHistory { get; set; } = new();
    public List<DeliveryTrackingPoint> TrackingPoints { get; set; } = new();

    public decimal CalculateSubtotal() => Items.Sum(i => i.Total);
}
