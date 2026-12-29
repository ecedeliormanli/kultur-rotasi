using KulturRotasi.Domain.Common;
using KulturRotasi.Domain.Routes;

namespace KulturRotasi.UnitTests.Domain;

public class RouteTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Stops_keep_the_given_order()
    {
        var route = TravelRoute.Create(1, " Ege ", [8, 9, 10], Now);

        Assert.Equal("Ege", route.Name);
        Assert.Equal([8, 9, 10], route.PlaceIds);
        Assert.Equal([1, 2, 3], route.Stops.Select(s => s.Position));
    }

    [Fact]
    public void Update_replaces_name_and_stops()
    {
        var route = TravelRoute.Create(1, "Ege", [8, 9], Now);

        route.Update("Akdeniz", [3, 2, 1], Now.AddHours(1));

        Assert.Equal("Akdeniz", route.Name);
        Assert.Equal([3, 2, 1], route.PlaceIds);
        Assert.Equal(Now.AddHours(1), route.UpdatedAt);
    }

    [Theory]
    [InlineData(new[] { 1 })]
    [InlineData(new[] { 1, 2, 1 })]
    public void Too_few_or_repeated_stops_are_rejected(int[] placeIds)
    {
        Assert.Throws<DomainException>(() => TravelRoute.Create(1, "X", placeIds, Now));
    }

    [Fact]
    public void Haversine_distance_matches_a_known_value()
    {
        // Ankara (Kızılay) → İstanbul (Sultanahmet): about 350 km in a straight line
        var ankara = new GeoPoint(1, 39.9208, 32.8541);
        var istanbul = new GeoPoint(2, 41.0086, 28.9802);

        Assert.InRange(RoutePlanner.DistanceKm(ankara, istanbul), 345, 355);
        Assert.Equal(0, RoutePlanner.DistanceKm(ankara, ankara), precision: 6);
    }

    [Fact]
    public void Nearest_neighbour_keeps_the_start_and_visits_the_closest_next()
    {
        // Points on a line, given out of order
        var stops = new[]
        {
            new GeoPoint(1, 38.0, 27.0),
            new GeoPoint(2, 38.0, 30.0),
            new GeoPoint(3, 38.0, 28.0),
            new GeoPoint(4, 38.0, 29.0),
        };

        Assert.Equal([1, 3, 4, 2], RoutePlanner.NearestNeighbourOrder(stops));
    }
}
