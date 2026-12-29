using KulturRotasi.Domain.Common;

namespace KulturRotasi.Domain.Routes;

/// <summary>
/// A user's trip plan: places in the order they will be visited.
/// (Named TravelRoute so it does not clash with ASP.NET Core's [Route] attribute.)
/// </summary>
public sealed class TravelRoute
{
    public const int NameMaxLength = 100;
    public const int MinStops = 2;
    public const int MaxStops = 25;

    private readonly List<RouteStop> _stops = [];

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<RouteStop> Stops => _stops.OrderBy(s => s.Position).ToList();

    private TravelRoute()
    {
        // Required by EF Core
    }

    public static TravelRoute Create(int userId, string name, IReadOnlyList<int> placeIds, DateTimeOffset now)
    {
        var route = new TravelRoute { UserId = userId, CreatedAt = now };
        route.Update(name, placeIds, now);
        return route;
    }

    /// <summary>Renames the route and replaces its stops, in the given order.</summary>
    public void Update(string name, IReadOnlyList<int> placeIds, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > NameMaxLength)
        {
            throw new DomainException($"Route name is required and must be at most {NameMaxLength} characters.");
        }

        if (placeIds.Count is < MinStops or > MaxStops)
        {
            throw new DomainException($"A route needs between {MinStops} and {MaxStops} stops.");
        }

        if (placeIds.Distinct().Count() != placeIds.Count)
        {
            throw new DomainException("A place can be on a route only once.");
        }

        Name = name.Trim();
        UpdatedAt = now;
        _stops.Clear();
        _stops.AddRange(placeIds.Select((placeId, index) => new RouteStop(index + 1, placeId)));
    }

    public IReadOnlyList<int> PlaceIds => Stops.Select(s => s.PlaceId).ToList();
}
