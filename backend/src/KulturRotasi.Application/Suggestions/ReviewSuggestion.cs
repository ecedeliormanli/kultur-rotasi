using FluentValidation;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Common;
using KulturRotasi.Domain.Common;
using KulturRotasi.Domain.Suggestions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace KulturRotasi.Application.Suggestions;

/// <summary>An admin approves a suggestion: a new place is created and appears on the map.</summary>
public sealed record ApproveSuggestionCommand(int SuggestionId, int AdminId);

/// <summary>An admin rejects a suggestion and says why.</summary>
public sealed record RejectSuggestionCommand(int SuggestionId, int AdminId, string Reason);

public sealed class RejectSuggestionValidator : AbstractValidator<RejectSuggestionCommand>
{
    public RejectSuggestionValidator() =>
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(PlaceSuggestion.ReasonMaxLength);
}

public sealed class ApproveSuggestionHandler(IAppDbContext db, TimeProvider clock, INotificationService notifications, HybridCache cache)
    : ICommandHandler<ApproveSuggestionCommand, SuggestionDto>
{
    public async Task<SuggestionDto> HandleAsync(ApproveSuggestionCommand command, CancellationToken cancellationToken)
    {
        var suggestion = await db.PlaceSuggestions.FindAsync([command.SuggestionId], cancellationToken)
            ?? throw new NotFoundException($"Suggestion {command.SuggestionId} was not found.");

        var slug = await UniqueSlugAsync(Slug.From(suggestion.Name), cancellationToken);
        var place = suggestion.Approve(command.AdminId, slug, clock.GetUtcNow());
        db.Places.Add(place);
        await db.SaveChangesAsync(cancellationToken);

        // Place counts per province are cached; a new place makes them stale
        await cache.RemoveByTagAsync(CacheTags.Places, cancellationToken);

        return await ReviewResult.NotifyAsync(db, notifications, suggestion, cancellationToken);
    }

    private async Task<string> UniqueSlugAsync(string baseSlug, CancellationToken cancellationToken)
    {
        if (baseSlug.Length == 0)
        {
            baseSlug = "place";
        }

        var taken = await db.Places
            .Where(p => p.Slug == baseSlug || p.Slug.StartsWith(baseSlug + "-"))
            .Select(p => p.Slug)
            .ToListAsync(cancellationToken);

        var slug = baseSlug;
        for (var n = 2; taken.Contains(slug); n++)
        {
            slug = $"{baseSlug}-{n}";
        }

        return slug;
    }
}

public sealed class RejectSuggestionHandler(IAppDbContext db, TimeProvider clock, INotificationService notifications)
    : ICommandHandler<RejectSuggestionCommand, SuggestionDto>
{
    public async Task<SuggestionDto> HandleAsync(RejectSuggestionCommand command, CancellationToken cancellationToken)
    {
        var suggestion = await db.PlaceSuggestions.FindAsync([command.SuggestionId], cancellationToken)
            ?? throw new NotFoundException($"Suggestion {command.SuggestionId} was not found.");

        suggestion.Reject(command.AdminId, command.Reason, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);

        return await ReviewResult.NotifyAsync(db, notifications, suggestion, cancellationToken);
    }
}

internal static class ReviewResult
{
    public static async Task<SuggestionDto> NotifyAsync(
        IAppDbContext db,
        INotificationService notifications,
        PlaceSuggestion suggestion,
        CancellationToken cancellationToken)
    {
        var dto = await db.PlaceSuggestions.AsNoTracking()
            .Where(s => s.Id == suggestion.Id)
            .ToDtos(db.Provinces)
            .SingleAsync(cancellationToken);

        await notifications.SuggestionReviewedAsync(suggestion.SuggestedById, dto, cancellationToken);
        return dto;
    }
}
