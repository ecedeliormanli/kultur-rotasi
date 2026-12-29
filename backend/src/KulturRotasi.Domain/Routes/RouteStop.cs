namespace KulturRotasi.Domain.Routes;

/// <summary>One place on a route. <see cref="Position"/> starts at 1.</summary>
public sealed class RouteStop
{
    public int RouteId { get; private set; }
    public int Position { get; private set; }
    public int PlaceId { get; private set; }

    private RouteStop()
    {
        // Required by EF Core
    }

    internal RouteStop(int position, int placeId)
    {
        Position = position;
        PlaceId = placeId;
    }
}
