using FoodDelivery.Application.Delivery.Routing;
using FoodDelivery.Domain.Common;

namespace FoodDelivery.Application.Delivery.Tracking;

public sealed class ActiveDelivery
{
    private readonly double[] _cumulativeKm;
    private readonly object _sync = new();
    private double _progressKm;

    public ActiveDelivery(Guid orderId, Guid courierId, Guid customerId, RoutePlan route, double speedKmh, bool simulated)
    {
        if (route.Points.Count < 2)
        {
            throw new ArgumentException("Route must contain at least two points.", nameof(route));
        }

        OrderId = orderId;
        CourierId = courierId;
        CustomerId = customerId;
        Route = route.Points;
        SpeedKmh = speedKmh;
        Simulated = simulated;

        _cumulativeKm = new double[Route.Count];
        for (var i = 1; i < Route.Count; i++)
        {
            _cumulativeKm[i] = _cumulativeKm[i - 1] + Route[i - 1].DistanceKmTo(Route[i]);
        }
    }

    public Guid OrderId { get; }
    public Guid CourierId { get; }
    public Guid CustomerId { get; }
    public IReadOnlyList<GeoPoint> Route { get; }
    public double SpeedKmh { get; }
    public bool Simulated { get; private set; }
    public double TotalKm => _cumulativeKm[^1];

    public double ProgressKm
    {
        get
        {
            lock (_sync)
            {
                return _progressKm;
            }
        }
    }

    public double RemainingKm => Math.Max(0, TotalKm - ProgressKm);
    public double ProgressRatio => TotalKm <= 0 ? 1 : Math.Clamp(ProgressKm / TotalKm, 0, 1);
    public bool HasArrived => RemainingKm <= 1e-6;
    public GeoPoint CurrentPosition => PositionAt(ProgressKm);
    public TimeSpan RemainingTime => TimeSpan.FromHours(SpeedKmh <= 0 ? 0 : RemainingKm / SpeedKmh);

    public GeoPoint Advance(TimeSpan elapsed)
    {
        lock (_sync)
        {
            _progressKm = Math.Min(TotalKm, _progressKm + SpeedKmh * elapsed.TotalHours);
            return PositionAt(_progressKm);
        }
    }

    public void SnapTo(GeoPoint position)
    {
        lock (_sync)
        {
            Simulated = false;
            _progressKm = Math.Max(_progressKm, NearestProgress(position));
        }
    }

    public void Finish()
    {
        lock (_sync)
        {
            _progressKm = TotalKm;
        }
    }

    private GeoPoint PositionAt(double progressKm)
    {
        if (progressKm <= 0)
        {
            return Route[0];
        }

        if (progressKm >= TotalKm)
        {
            return Route[^1];
        }

        var index = Array.BinarySearch(_cumulativeKm, progressKm);
        if (index >= 0)
        {
            return Route[index];
        }

        var next = ~index;
        var previous = next - 1;
        var segment = _cumulativeKm[next] - _cumulativeKm[previous];
        var t = segment <= 0 ? 0 : (progressKm - _cumulativeKm[previous]) / segment;
        var a = Route[previous];
        var b = Route[next];
        return new GeoPoint(a.Latitude + (b.Latitude - a.Latitude) * t, a.Longitude + (b.Longitude - a.Longitude) * t);
    }

    private double NearestProgress(GeoPoint position)
    {
        var best = 0;
        var bestDistance = double.MaxValue;
        for (var i = 0; i < Route.Count; i++)
        {
            var distance = Route[i].DistanceKmTo(position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return _cumulativeKm[best];
    }
}
