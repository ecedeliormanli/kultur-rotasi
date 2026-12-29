using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Common;
using KulturRotasi.Application.Places;
using KulturRotasi.Domain.Favorites;
using Microsoft.EntityFrameworkCore;

namespace KulturRotasi.Application.Favorites;

/// <summary>Saves a place to the user's favourites. Saving it again changes nothing.</summary>
public sealed record AddFavoriteCommand(int UserId, string PlaceSlug);

/// <summary>Removes a place from the user's favourites, if it is there.</summary>
public sealed record RemoveFavoriteCommand(int UserId, string PlaceSlug);

/// <summary>The user's favourite places, most recently saved first.</summary>
public sealed record ListFavoritesQuery(int UserId, string Language);

public sealed class AddFavoriteHandler(IAppDbContext db, TimeProvider clock) : ICommandHandler<AddFavoriteCommand, bool>
{
    public async Task<bool> HandleAsync(AddFavoriteCommand command, CancellationToken cancellationToken)
    {
        var placeId = await db.Places
            .Where(p => p.Slug == command.PlaceSlug)
            .Select(p => (int?)p.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Place '{command.PlaceSlug}' was not found.");

        if (await db.Favorites.AnyAsync(f => f.UserId == command.UserId && f.PlaceId == placeId, cancellationToken))
        {
            return false;
        }

        db.Favorites.Add(new Favorite(command.UserId, placeId, clock.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public sealed class RemoveFavoriteHandler(IAppDbContext db) : ICommandHandler<RemoveFavoriteCommand, bool>
{
    public async Task<bool> HandleAsync(RemoveFavoriteCommand command, CancellationToken cancellationToken)
    {
        // One DELETE statement, no need to load the row first
        var deleted = await db.Favorites
            .Where(f => f.UserId == command.UserId && db.Places.Any(p => p.Id == f.PlaceId && p.Slug == command.PlaceSlug))
            .ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }
}

public sealed class ListFavoritesHandler(IAppDbContext db) : IQueryHandler<ListFavoritesQuery, IReadOnlyList<PlaceSummaryDto>>
{
    public async Task<IReadOnlyList<PlaceSummaryDto>> HandleAsync(ListFavoritesQuery query, CancellationToken cancellationToken) =>
        await db.Favorites.AsNoTracking()
            .Where(f => f.UserId == query.UserId)
            .OrderByDescending(f => f.CreatedAt)
            .Join(db.Places, f => f.PlaceId, p => p.Id, (_, p) => p)
            .Select(PlaceQueries.ToSummary(query.Language))
            .ToListAsync(cancellationToken);
}
