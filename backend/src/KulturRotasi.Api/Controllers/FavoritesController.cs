using KulturRotasi.Api.Auth;
using KulturRotasi.Api.Infrastructure;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Favorites;
using KulturRotasi.Application.Places;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KulturRotasi.Api.Controllers;

/// <summary>The signed-in user's favourite places.</summary>
[ApiController]
[Route("api/me/favorites")]
[Authorize]
public sealed class FavoritesController : ControllerBase
{
    /// <summary>Favourite places, most recently saved first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PlaceSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IReadOnlyList<PlaceSummaryDto>> List(
        [FromServices] IQueryHandler<ListFavoritesQuery, IReadOnlyList<PlaceSummaryDto>> handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new ListFavoritesQuery(User.GetUserId(), RequestLanguage.Current), cancellationToken);

    /// <summary>Saves a place. Saving it again is not an error (idempotent PUT).</summary>
    [HttpPut("{slug}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Add(
        [FromServices] ICommandHandler<AddFavoriteCommand, bool> handler,
        string slug,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new AddFavoriteCommand(User.GetUserId(), slug), cancellationToken);
        return NoContent();
    }

    /// <summary>Removes a place from the favourites.</summary>
    [HttpDelete("{slug}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove(
        [FromServices] ICommandHandler<RemoveFavoriteCommand, bool> handler,
        string slug,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new RemoveFavoriteCommand(User.GetUserId(), slug), cancellationToken);
        return NoContent();
    }
}
