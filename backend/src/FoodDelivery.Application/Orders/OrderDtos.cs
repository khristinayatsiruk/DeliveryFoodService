using System.ComponentModel.DataAnnotations;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Orders;

public sealed record CheckoutRequest(
    DeliveryType DeliveryType,
    PaymentType PaymentType,
    Guid? AddressId,
    [StringLength(500)] string? Comment,
    [Range(0, 100000)] decimal UseBonus = 0);

public sealed record ReorderRequest(
    PaymentType? PaymentType,
    [Range(0, 100000)] decimal UseBonus = 0);

public sealed record PriceAdjustmentDto(string Code, string Description, decimal Amount);

public sealed record CheckoutQuoteDto(
    Guid RestaurantId,
    string RestaurantName,
    string DeliveryType,
    double DistanceKm,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Discount,
    decimal BonusUsed,
    decimal Total,
    int EstimatedMinutes,
    decimal AvailableBonus,
    IReadOnlyList<PriceAdjustmentDto> Adjustments,
    bool CanPlaceOrder,
    string? ValidationError);

public sealed record OrderSummaryDto(
    Guid Id,
    Guid RestaurantId,
    string RestaurantName,
    string Status,
    string DeliveryType,
    string PaymentType,
    decimal Total,
    int ItemsCount,
    DateTime CreatedAt,
    DateTime? EstimatedDeliveryAt,
    string CustomerName,
    string? CourierName);

public sealed record OrderItemDto(Guid DishId, string DishName, decimal UnitPrice, int Quantity, decimal Total);

public sealed record OrderStatusChangeDto(string Status, DateTime ChangedAt);

public sealed record OrderDetailsDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    Guid RestaurantId,
    string RestaurantName,
    Guid? CourierId,
    string Status,
    string DeliveryType,
    string PaymentType,
    string? PaymentStatus,
    string? DeliveryAddress,
    double? DeliveryLatitude,
    double? DeliveryLongitude,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Discount,
    decimal BonusUsed,
    decimal Total,
    string? Comment,
    DateTime CreatedAt,
    DateTime? EstimatedDeliveryAt,
    bool CanBeCancelled,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<OrderStatusChangeDto> History);

public sealed record OrderFilter
{
    public OrderStatus? Status { get; init; }
    public Guid? RestaurantId { get; init; }
    public Guid? CustomerId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public enum OrderAction
{
    Accept,
    StartPreparing,
    MarkDelivered,
    Cancel
}

public sealed record ChangeOrderStatusRequest(OrderAction Action);
