using System.ComponentModel.DataAnnotations;

namespace FoodDelivery.Application.Delivery.Tracking;

public sealed record GeoPointDto(double Latitude, double Longitude);

public sealed record TrackingPlaceDto(string Name, double Latitude, double Longitude);

public sealed record TrackingCourierDto(Guid Id, string FullName, string? Phone, string Vehicle, double? Latitude, double? Longitude);

public sealed record OrderTrackingDto(
    Guid OrderId,
    string Status,
    string DeliveryType,
    TrackingPlaceDto Restaurant,
    TrackingPlaceDto? Destination,
    TrackingCourierDto? Courier,
    IReadOnlyList<GeoPointDto> Route,
    IReadOnlyList<GeoPointDto> Traveled,
    double? DistanceKm,
    double? RemainingKm,
    double Progress,
    DateTime? EstimatedArrivalAt,
    bool IsLive);

public sealed record CourierLocationPush(
    Guid OrderId,
    Guid CourierId,
    double Latitude,
    double Longitude,
    double Progress,
    double RemainingKm,
    DateTime EstimatedArrivalAt,
    DateTime RecordedAt);

public sealed record CourierLocationRequest(
    [Range(-90, 90)] double Latitude,
    [Range(-180, 180)] double Longitude);

public sealed record DispatchRequest(Guid? CourierId);

public sealed record TrackingSnapshot(
    Guid OrderId,
    Guid CustomerId,
    string Status,
    string DeliveryType,
    string RestaurantName,
    double RestaurantLatitude,
    double RestaurantLongitude,
    string? DeliveryAddress,
    double? DeliveryLatitude,
    double? DeliveryLongitude,
    DateTime? EstimatedDeliveryAt,
    TrackingCourierDto? Courier,
    IReadOnlyList<GeoPointDto> Traveled);
