using KulturRotasi.Application.Abstractions;
using KulturRotasi.Domain.Suggestions;
using Microsoft.EntityFrameworkCore;

namespace KulturRotasi.Application.Suggestions;

/// <summary>
/// Suggestions, newest first. With <see cref="UserId"/> only that user's own suggestions;
/// without it every user's (admin view). <see cref="Status"/> filters by review state.
/// </summary>
public sealed record ListSuggestionsQuery(int? UserId, SuggestionStatus? Status);

public sealed class ListSuggestionsHandler(IAppDbContext db) : IQueryHandler<ListSuggestionsQuery, IReadOnlyList<SuggestionDto>>
{
    public async Task<IReadOnlyList<SuggestionDto>> HandleAsync(ListSuggestionsQuery query, CancellationToken cancellationToken)
    {
        var suggestions = db.PlaceSuggestions.AsNoTracking();

        if (query.UserId is { } userId)
        {
            suggestions = suggestions.Where(s => s.SuggestedById == userId);
        }

        if (query.Status is { } status)
        {
            suggestions = suggestions.Where(s => s.Status == status);
        }

        return await suggestions
            .OrderByDescending(s => s.Id)
            .Take(200)
            .ToDtos(db.Provinces)
            .ToListAsync(cancellationToken);
    }
}
