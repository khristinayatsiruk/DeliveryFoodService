namespace FoodDelivery.Domain.Entities;

public class DeliveryTrackingPoint
{
    public long Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid CourierId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    public Order? Order { get; set; }
    public Courier? Courier { get; set; }
}
