namespace FoodDelivery.Infrastructure.Routing;

public sealed record SimulatedRouteRequest(double[] Origin, double[] Destination, string Profile);

public sealed record SimulatedRouteResponse(string Status, double[][] Geometry, int DistanceMeters, int DurationSeconds);

public sealed class RouteSimulator
{
    private const double EarthRadiusMeters = 6371000;
    private const double BlockMeters = 350;
    private const double SampleMeters = 40;
    private const double GridAngleRadians = 0.35;

    private static readonly IReadOnlyDictionary<string, double> ProfileSpeedsMps = new Dictionary<string, double>
    {
        ["cycling"] = 15 / 3.6,
        ["scooter"] = 25 / 3.6,
        ["driving"] = 30 / 3.6
    };

    public SimulatedRouteResponse Simulate(SimulatedRouteRequest request)
    {
        if (request.Origin.Length != 2 || request.Destination.Length != 2)
        {
            return new SimulatedRouteResponse("InvalidInput", Array.Empty<double[]>(), 0, 0);
        }

        if (!ProfileSpeedsMps.TryGetValue(request.Profile, out var speed))
        {
            return new SimulatedRouteResponse("UnknownProfile", Array.Empty<double[]>(), 0, 0);
        }

        var origin = (Lng: request.Origin[0], Lat: request.Origin[1]);
        var destination = (Lng: request.Destination[0], Lat: request.Destination[1]);
        var waypoints = BuildStreetWaypoints(origin, destination);
        var geometry = Densify(waypoints);

        var distance = 0d;
        for (var i = 1; i < geometry.Count; i++)
        {
            distance += Haversine(geometry[i - 1], geometry[i]);
        }

        var duration = (int)Math.Round(distance / speed + waypoints.Count * 8);
        return new SimulatedRouteResponse(
            "Ok",
            geometry.Select(p => new[] { Math.Round(p.Lng, 6), Math.Round(p.Lat, 6) }).ToArray(),
            (int)Math.Round(distance),
            duration);
    }

    private static List<(double Lng, double Lat)> BuildStreetWaypoints((double Lng, double Lat) origin, (double Lng, double Lat) destination)
    {
        var metersPerDegLat = Math.PI * EarthRadiusMeters / 180;
        var metersPerDegLng = metersPerDegLat * Math.Cos(origin.Lat * Math.PI / 180);

        var dx = (destination.Lng - origin.Lng) * metersPerDegLng;
        var dy = (destination.Lat - origin.Lat) * metersPerDegLat;

        var cos = Math.Cos(GridAngleRadians);
        var sin = Math.Sin(GridAngleRadians);
        var along = dx * cos + dy * sin;
        var across = -dx * sin + dy * cos;

        var steps = Math.Clamp((int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / BlockMeters), 1, 12);
        var random = new Random(HashCode.Combine(Math.Round(origin.Lat, 5), Math.Round(origin.Lng, 5), Math.Round(destination.Lat, 5), Math.Round(destination.Lng, 5)));

        var points = new List<(double Lng, double Lat)> { origin };
        double u = 0, v = 0;
        for (var i = 1; i <= steps; i++)
        {
            var share = i == steps ? 1 : (double)i / steps + (random.NextDouble() - 0.5) / (steps * 2);
            var targetU = along * share;
            var targetV = across * share;

            if (random.Next(2) == 0)
            {
                u = targetU;
                points.Add(ToGeo(origin, u, v, cos, sin, metersPerDegLat, metersPerDegLng));
                v = targetV;
            }
            else
            {
                v = targetV;
                points.Add(ToGeo(origin, u, v, cos, sin, metersPerDegLat, metersPerDegLng));
                u = targetU;
            }

            points.Add(ToGeo(origin, u, v, cos, sin, metersPerDegLat, metersPerDegLng));
        }

        points[^1] = destination;
        return points.Where((p, i) => i == 0 || Haversine(points[i - 1], p) > 1).ToList();
    }

    private static (double Lng, double Lat) ToGeo((double Lng, double Lat) origin, double u, double v, double cos, double sin, double perLat, double perLng)
    {
        var x = u * cos - v * sin;
        var y = u * sin + v * cos;
        return (origin.Lng + x / perLng, origin.Lat + y / perLat);
    }

    private static List<(double Lng, double Lat)> Densify(List<(double Lng, double Lat)> waypoints)
    {
        var result = new List<(double Lng, double Lat)> { waypoints[0] };
        for (var i = 1; i < waypoints.Count; i++)
        {
            var a = waypoints[i - 1];
            var b = waypoints[i];
            var parts = Math.Max(1, (int)Math.Ceiling(Haversine(a, b) / SampleMeters));
            for (var k = 1; k <= parts; k++)
            {
                var t = (double)k / parts;
                result.Add((a.Lng + (b.Lng - a.Lng) * t, a.Lat + (b.Lat - a.Lat) * t));
            }
        }

        return result;
    }

    private static double Haversine((double Lng, double Lat) a, (double Lng, double Lat) b)
    {
        var dLat = (b.Lat - a.Lat) * Math.PI / 180;
        var dLng = (b.Lng - a.Lng) * Math.PI / 180;
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(a.Lat * Math.PI / 180) * Math.Cos(b.Lat * Math.PI / 180) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return EarthRadiusMeters * 2 * Math.Atan2(Math.Sqrt(h), Math.Sqrt(1 - h));
    }
}
