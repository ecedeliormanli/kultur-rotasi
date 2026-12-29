using KulturRotasi.Api.Auth;
using KulturRotasi.Api.Infrastructure;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KulturRotasi.Api.Controllers;

/// <summary>
/// Trip routes: places in visiting order with straight-line distances between them.
/// Each user sees only their own routes; anyone else's route id answers 404.
/// </summary>
[ApiController]
[Route("api/routes")]
[Authorize]
public sealed class RoutesController : ControllerBase
{
    /// <summary>The user's routes, most recently changed first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RouteSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<RouteSummaryDto>> List(
        [FromServices] IQueryHandler<ListRoutesQuery, IReadOnlyList<RouteSummaryDto>> handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new ListRoutesQuery(User.GetUserId()), cancellationToken);

    /// <summary>One route with its stops and leg distances.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RouteDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<RouteDetailsDto> Get(
        [FromServices] IQueryHandler<GetRouteQuery, RouteDetailsDto> handler,
        int id,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new GetRouteQuery(id, User.GetUserId(), RequestLanguage.Current), cancellationToken);

    /// <summary>The route as GeoJSON: a LineString for the path and a Point per stop, ready for Leaflet.</summary>
    [HttpGet("{id:int}/geojson")]
    [Produces(GeoJsonMapper.ContentType)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GeoJson(
        [FromServices] IQueryHandler<GetRouteQuery, RouteDetailsDto> handler,
        int id,
        CancellationToken cancellationToken)
    {
        var route = await handler.HandleAsync(new GetRouteQuery(id, User.GetUserId(), RequestLanguage.Current), cancellationToken);
        return Ok(GeoJsonMapper.ToFeatureCollection(route));
    }

    /// <summary>Creates a route from place slugs (2–25), in visiting order.</summary>
    [HttpPost]
    [ProducesResponseType<RouteDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RouteDetailsDto>> Create(
        [FromServices] ICommandHandler<CreateRouteCommand, RouteDetailsDto> handler,
        RouteRequest request,
        CancellationToken cancellationToken)
    {
        var route = await handler.HandleAsync(
            new CreateRouteCommand(User.GetUserId(), request.Name, request.PlaceSlugs, RequestLanguage.Current),
            cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = route.Id }, route);
    }

    /// <summary>Renames the route and replaces its stops.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<RouteDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<RouteDetailsDto> Update(
        [FromServices] ICommandHandler<UpdateRouteCommand, RouteDetailsDto> handler,
        int id,
        RouteRequest request,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(
            new UpdateRouteCommand(id, User.GetUserId(), request.Name, request.PlaceSlugs, RequestLanguage.Current),
            cancellationToken);

    /// <summary>Reorders the stops to make the route shorter (nearest neighbour, the first stop stays first).</summary>
    [HttpPost("{id:int}/optimize")]
    [ProducesResponseType<RouteDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<RouteDetailsDto> Optimize(
        [FromServices] ICommandHandler<OptimizeRouteCommand, RouteDetailsDto> handler,
        int id,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new OptimizeRouteCommand(id, User.GetUserId(), RequestLanguage.Current), cancellationToken);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromServices] ICommandHandler<DeleteRouteCommand, bool> handler,
        int id,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new DeleteRouteCommand(id, User.GetUserId()), cancellationToken);
        return NoContent();
    }
}

/// <param name="Name">Route name, e.g. "Ege turu".</param>
/// <param name="PlaceSlugs">Place slugs in visiting order, e.g. ["ephesus", "pergamon"].</param>
public sealed record RouteRequest(string Name, IReadOnlyList<string> PlaceSlugs);
