using KulturRotasi.Domain.Common;

namespace KulturRotasi.Domain.Routes;

/// <summary>Distance and ordering helpers for routes. Straight-line (great-circle) distances, not road distances.</summary>
public static class RoutePlanner
{
    private const double EarthRadiusKm = 6371.0088;

    /// <summary>Great-circle distance between two points (haversine formula).</summary>
    public static double DistanceKm(GeoPoint from, GeoPoint to)
    {
        var dLat = ToRadians(to.Latitude - from.Latitude);
        var dLon = ToRadians(to.Longitude - from.Longitude);
        var a = Math.Pow(Math.Sin(dLat / 2), 2)
            + Math.Cos(ToRadians(from.Latitude)) * Math.Cos(ToRadians(to.Latitude)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>
    /// Reorders the stops with the nearest-neighbour heuristic: keep the first stop,
    /// then always go to the closest place not visited yet. Fast and usually good, not always optimal.
    /// </summary>
    public static IReadOnlyList<int> NearestNeighbourOrder(IReadOnlyList<GeoPoint> stops)
    {
        if (stops.Count == 0)
        {
            throw new DomainException("A route needs at least one stop.");
        }

        var remaining = stops.Skip(1).ToList();
        var order = new List<int> { stops[0].Id };
        var current = stops[0];

        while (remaining.Count > 0)
        {
            var next = remaining.MinBy(candidate => DistanceKm(current, candidate))!;
            order.Add(next.Id);
            remaining.Remove(next);
            current = next;
        }

        return order;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}

/// <summary>A place's id and position, enough for distance calculations.</summary>
public sealed record GeoPoint(int Id, double Latitude, double Longitude);
