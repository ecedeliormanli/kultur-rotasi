using FluentValidation;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Common;
using KulturRotasi.Application.Places;
using KulturRotasi.Domain.Routes;
using Microsoft.EntityFrameworkCore;

namespace KulturRotasi.Application.Routes;

/// <summary>Creates a route from place slugs, in visiting order.</summary>
public sealed record CreateRouteCommand(int UserId, string Name, IReadOnlyList<string> PlaceSlugs, string Language);

/// <summary>Renames a route and replaces its stops.</summary>
public sealed record UpdateRouteCommand(int RouteId, int UserId, string Name, IReadOnlyList<string> PlaceSlugs, string Language);

/// <summary>Reorders the stops to shorten the route (nearest neighbour from the first stop).</summary>
public sealed record OptimizeRouteCommand(int RouteId, int UserId, string Language);

public sealed record DeleteRouteCommand(int RouteId, int UserId);

/// <summary>One of the user's routes with its stops. Other users' routes are "not found".</summary>
public sealed record GetRouteQuery(int RouteId, int UserId, string Language);

public sealed record ListRoutesQuery(int UserId);

public sealed class CreateRouteValidator : AbstractValidator<CreateRouteCommand>
{
    public CreateRouteValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(TravelRoute.NameMaxLength);
        RuleFor(c => c.PlaceSlugs).NotNull().Must(s => s.Count is >= TravelRoute.MinStops and <= TravelRoute.MaxStops)
            .WithMessage($"A route needs between {TravelRoute.MinStops} and {TravelRoute.MaxStops} stops.");
    }
}

public sealed class UpdateRouteValidator : AbstractValidator<UpdateRouteCommand>
{
    public UpdateRouteValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(TravelRoute.NameMaxLength);
        RuleFor(c => c.PlaceSlugs).NotNull().Must(s => s.Count is >= TravelRoute.MinStops and <= TravelRoute.MaxStops)
            .WithMessage($"A route needs between {TravelRoute.MinStops} and {TravelRoute.MaxStops} stops.");
    }
}

internal static class RouteReader
{
    /// <summary>Turns slugs into place ids, keeping the order. Unknown slugs are a 404.</summary>
    public static async Task<IReadOnlyList<int>> PlaceIdsAsync(this IAppDbContext db, IReadOnlyList<string> slugs, CancellationToken cancellationToken)
    {
        var normalized = slugs.Select(s => s.Trim().ToLowerInvariant()).ToList();
        var ids = await db.Places
            .Where(p => normalized.Contains(p.Slug))
            .ToDictionaryAsync(p => p.Slug, p => p.Id, cancellationToken);

        var missing = normalized.Where(s => !ids.ContainsKey(s)).ToList();
        if (missing.Count > 0)
        {
            throw new NotFoundException($"Unknown place(s): {string.Join(", ", missing)}.");
        }

        return normalized.Select(s => ids[s]).ToList();
    }

    public static async Task<TravelRoute> FindOwnRouteAsync(this IAppDbContext db, int routeId, int userId, CancellationToken cancellationToken) =>
        await db.Routes.SingleOrDefaultAsync(r => r.Id == routeId && r.UserId == userId, cancellationToken)
        ?? throw new NotFoundException($"Route {routeId} was not found.");

    /// <summary>Loads the stops' places and adds the distance of every leg.</summary>
    public static async Task<RouteDetailsDto> ToDetailsAsync(this IAppDbContext db, TravelRoute route, string language, CancellationToken cancellationToken)
    {
        var placeIds = route.PlaceIds;
        var places = await db.Places.AsNoTracking()
            .Where(p => placeIds.Contains(p.Id))
            .Select(PlaceQueries.ToSummary(language))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var stops = new List<RouteStopDto>();
        PlaceSummaryDto? previous = null;
        foreach (var stop in route.Stops)
        {
            var place = places[stop.PlaceId];
            var distance = previous is null ? 0 : Distance(previous, place);
            stops.Add(new RouteStopDto(stop.Position, place, Math.Round(distance, 2)));
            previous = place;
        }

        return new RouteDetailsDto(route.Id, route.Name, stops, Math.Round(stops.Sum(s => s.DistanceFromPreviousKm), 2), route.UpdatedAt);
    }

    private static double Distance(PlaceSummaryDto from, PlaceSummaryDto to) =>
        RoutePlanner.DistanceKm(new GeoPoint(from.Id, from.Latitude, from.Longitude), new GeoPoint(to.Id, to.Latitude, to.Longitude));
}

public sealed class CreateRouteHandler(IAppDbContext db, TimeProvider clock) : ICommandHandler<CreateRouteCommand, RouteDetailsDto>
{
    public async Task<RouteDetailsDto> HandleAsync(CreateRouteCommand command, CancellationToken cancellationToken)
    {
        var placeIds = await db.PlaceIdsAsync(command.PlaceSlugs, cancellationToken);
        var route = TravelRoute.Create(command.UserId, command.Name, placeIds, clock.GetUtcNow());

        db.Routes.Add(route);
        await db.SaveChangesAsync(cancellationToken);
        return await db.ToDetailsAsync(route, command.Language, cancellationToken);
    }
}

public sealed class UpdateRouteHandler(IAppDbContext db, TimeProvider clock) : ICommandHandler<UpdateRouteCommand, RouteDetailsDto>
{
    public async Task<RouteDetailsDto> HandleAsync(UpdateRouteCommand command, CancellationToken cancellationToken)
    {
        var route = await db.FindOwnRouteAsync(command.RouteId, command.UserId, cancellationToken);
        var placeIds = await db.PlaceIdsAsync(command.PlaceSlugs, cancellationToken);

        route.Update(command.Name, placeIds, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return await db.ToDetailsAsync(route, command.Language, cancellationToken);
    }
}

public sealed class OptimizeRouteHandler(IAppDbContext db, TimeProvider clock) : ICommandHandler<OptimizeRouteCommand, RouteDetailsDto>
{
    public async Task<RouteDetailsDto> HandleAsync(OptimizeRouteCommand command, CancellationToken cancellationToken)
    {
        var route = await db.FindOwnRouteAsync(command.RouteId, command.UserId, cancellationToken);
        var placeIds = route.PlaceIds;

        var points = await db.Places.AsNoTracking()
            .Where(p => placeIds.Contains(p.Id))
            .Select(p => new GeoPoint(p.Id, p.Location.Y, p.Location.X))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var order = RoutePlanner.NearestNeighbourOrder(placeIds.Select(id => points[id]).ToList());
        route.Update(route.Name, order, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return await db.ToDetailsAsync(route, command.Language, cancellationToken);
    }
}

public sealed class DeleteRouteHandler(IAppDbContext db) : ICommandHandler<DeleteRouteCommand, bool>
{
    public async Task<bool> HandleAsync(DeleteRouteCommand command, CancellationToken cancellationToken)
    {
        var route = await db.FindOwnRouteAsync(command.RouteId, command.UserId, cancellationToken);
        db.Routes.Remove(route);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public sealed class GetRouteHandler(IAppDbContext db) : IQueryHandler<GetRouteQuery, RouteDetailsDto>
{
    public async Task<RouteDetailsDto> HandleAsync(GetRouteQuery query, CancellationToken cancellationToken)
    {
        var route = await db.FindOwnRouteAsync(query.RouteId, query.UserId, cancellationToken);
        return await db.ToDetailsAsync(route, query.Language, cancellationToken);
    }
}

public sealed class ListRoutesHandler(IAppDbContext db) : IQueryHandler<ListRoutesQuery, IReadOnlyList<RouteSummaryDto>>
{
    public async Task<IReadOnlyList<RouteSummaryDto>> HandleAsync(ListRoutesQuery query, CancellationToken cancellationToken)
    {
        var routes = await db.Routes.AsNoTracking()
            .Where(r => r.UserId == query.UserId)
            .OrderByDescending(r => r.UpdatedAt)
            .ToListAsync(cancellationToken);

        var placeIds = routes.SelectMany(r => r.PlaceIds).Distinct().ToList();
        var points = await db.Places.AsNoTracking()
            .Where(p => placeIds.Contains(p.Id))
            .Select(p => new GeoPoint(p.Id, p.Location.Y, p.Location.X))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return routes
            .Select(r => new RouteSummaryDto(r.Id, r.Name, r.Stops.Count, Math.Round(TotalKm(r, points), 2), r.UpdatedAt))
            .ToList();
    }

    private static double TotalKm(TravelRoute route, Dictionary<int, GeoPoint> points) =>
        route.PlaceIds.Zip(route.PlaceIds.Skip(1)).Sum(leg => RoutePlanner.DistanceKm(points[leg.First], points[leg.Second]));
}
