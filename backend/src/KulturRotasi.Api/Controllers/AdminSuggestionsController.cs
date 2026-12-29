using KulturRotasi.Api.Auth;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Suggestions;
using KulturRotasi.Domain.Suggestions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KulturRotasi.Api.Controllers;

/// <summary>Review of suggested places. Admins only.</summary>
[ApiController]
[Route("api/admin/suggestions")]
[Authorize(Policy = AuthClaims.AdminPolicy)]
public sealed class AdminSuggestionsController : ControllerBase
{
    /// <summary>Lists suggestions from every user, newest first.</summary>
    /// <param name="status">Only suggestions in this state, e.g. Pending.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SuggestionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IReadOnlyList<SuggestionDto>> List(
        [FromServices] IQueryHandler<ListSuggestionsQuery, IReadOnlyList<SuggestionDto>> handler,
        SuggestionStatus? status,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new ListSuggestionsQuery(UserId: null, status), cancellationToken);

    /// <summary>Approves a pending suggestion. A new place is created and shows on the map.</summary>
    [HttpPost("{id:int}/approve")]
    [ProducesResponseType<SuggestionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<SuggestionDto> Approve(
        [FromServices] ICommandHandler<ApproveSuggestionCommand, SuggestionDto> handler,
        int id,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new ApproveSuggestionCommand(id, User.GetUserId()), cancellationToken);

    /// <summary>Rejects a pending suggestion with a reason the user can see.</summary>
    [HttpPost("{id:int}/reject")]
    [ProducesResponseType<SuggestionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<SuggestionDto> Reject(
        [FromServices] ICommandHandler<RejectSuggestionCommand, SuggestionDto> handler,
        int id,
        RejectSuggestionRequest request,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new RejectSuggestionCommand(id, User.GetUserId(), request.Reason), cancellationToken);
}

public sealed record RejectSuggestionRequest(string Reason);
