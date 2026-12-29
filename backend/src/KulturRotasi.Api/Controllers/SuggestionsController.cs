using KulturRotasi.Api.Auth;
using KulturRotasi.Api.Infrastructure;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Suggestions;
using KulturRotasi.Domain.Places;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KulturRotasi.Api.Controllers;

/// <summary>Signed-in users suggest new places. A suggestion shows on the map after an admin approves it.</summary>
[ApiController]
[Route("api/suggestions")]
[Authorize]
public sealed class SuggestionsController : ControllerBase
{
    /// <summary>Suggests a place. The province is found from the coordinates; points outside Türkiye are rejected.</summary>
    [HttpPost]
    [ProducesResponseType<SuggestionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SuggestionDto>> Create(
        [FromServices] ICommandHandler<SuggestPlaceCommand, SuggestionDto> handler,
        SuggestPlaceRequest request,
        CancellationToken cancellationToken)
    {
        var suggestion = await handler.HandleAsync(
            new SuggestPlaceCommand(
                User.GetUserId(),
                request.Language ?? RequestLanguage.Current,
                request.Name,
                request.Description ?? "",
                request.Type,
                request.Latitude,
                request.Longitude),
            cancellationToken);

        return CreatedAtAction(nameof(Mine), suggestion);
    }

    /// <summary>The signed-in user's own suggestions and their review status.</summary>
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<SuggestionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IReadOnlyList<SuggestionDto>> Mine(
        [FromServices] IQueryHandler<ListSuggestionsQuery, IReadOnlyList<SuggestionDto>> handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new ListSuggestionsQuery(User.GetUserId(), Status: null), cancellationToken);
}

/// <param name="Language">Language of the name and description (tr or en). Defaults to the request language.</param>
public sealed record SuggestPlaceRequest(
    string Name,
    string? Description,
    PlaceType Type,
    double Latitude,
    double Longitude,
    string? Language);
