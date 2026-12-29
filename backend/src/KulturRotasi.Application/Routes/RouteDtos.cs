using KulturRotasi.Application.Places;

namespace KulturRotasi.Application.Routes;

/// <summary>A route in a list: name, number of stops and total straight-line length.</summary>
public sealed record RouteSummaryDto(int Id, string Name, int StopCount, double TotalDistanceKm, DateTimeOffset UpdatedAt);

/// <summary>One stop with the distance from the previous stop (0 for the first).</summary>
public sealed record RouteStopDto(int Position, PlaceSummaryDto Place, double DistanceFromPreviousKm);

public sealed record RouteDetailsDto(int Id, string Name, IReadOnlyList<RouteStopDto> Stops, double TotalDistanceKm, DateTimeOffset UpdatedAt);
