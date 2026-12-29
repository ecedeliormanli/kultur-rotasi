using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace KulturRotasi.Application.Provinces.GetProvinces;

/// <summary>All 81 provinces with the number of places inside each one.</summary>
public sealed record GetProvincesQuery;

public sealed class GetProvincesHandler(IAppDbContext db, HybridCache cache) : IQueryHandler<GetProvincesQuery, IReadOnlyList<ProvinceDto>>
{
    // 81 point-in-polygon counts are the slowest query in the API, and the answer only changes when a place is added
    public async Task<IReadOnlyList<ProvinceDto>> HandleAsync(GetProvincesQuery query, CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(
            "provinces:list",
            LoadAsync,
            tags: [CacheTags.Places],
            cancellationToken: cancellationToken);

    private async ValueTask<IReadOnlyList<ProvinceDto>> LoadAsync(CancellationToken cancellationToken) =>
        await db.Provinces.AsNoTracking()
            .OrderBy(p => p.Id)
            // Counted spatially (point-in-polygon), not through the ProvinceId column
            .Select(p => new ProvinceDto(p.Id, p.Name, db.Places.Count(place => p.Boundary.Contains(place.Location))))
            .ToListAsync(cancellationToken);
}
