using System.ComponentModel.DataAnnotations;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery.Couriers;

public sealed record CourierDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    string? Phone,
    string Vehicle,
    bool IsAvailable,
    double? Latitude,
    double? Longitude,
    Guid? ActiveOrderId,
    int DeliveredOrders);

public sealed record CreateCourierRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password,
    [Required, StringLength(200, MinimumLength = 2)] string FullName,
    [Phone, StringLength(32)] string? Phone,
    VehicleType Vehicle,
    [Range(-90, 90)] double? Latitude,
    [Range(-180, 180)] double? Longitude);

public sealed record UpdateCourierRequest(
    [Required, StringLength(200, MinimumLength = 2)] string FullName,
    [Phone, StringLength(32)] string? Phone,
    VehicleType Vehicle,
    bool IsAvailable);

public sealed record CourierActiveDeliveryDto(
    Guid OrderId,
    string RestaurantName,
    string? DeliveryAddress,
    string CustomerName,
    string? CustomerPhone,
    string PaymentType,
    decimal Total,
    double RemainingKm,
    bool Simulated);
