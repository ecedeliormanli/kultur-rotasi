using KulturRotasi.Domain.Places;
using KulturRotasi.Domain.Suggestions;

namespace KulturRotasi.Application.Suggestions;

/// <summary>A suggested place and where it is in the review process.</summary>
public sealed record SuggestionDto(
    int Id,
    string Name,
    string Description,
    string Language,
    PlaceType Type,
    double Latitude,
    double Longitude,
    int ProvinceId,
    string ProvinceName,
    SuggestionStatus Status,
    string SuggestedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt,
    string? RejectionReason,
    string? PlaceSlug);

internal static class SuggestionProjection
{
    public static IQueryable<SuggestionDto> ToDtos(this IQueryable<PlaceSuggestion> suggestions, IQueryable<Domain.Provinces.Province> provinces) =>
        suggestions.Select(s => new SuggestionDto(
            s.Id,
            s.Name,
            s.Description,
            s.LanguageCode,
            s.Type,
            s.Location.Y,
            s.Location.X,
            s.ProvinceId,
            provinces.Where(p => p.Id == s.ProvinceId).Select(p => p.Name).First(),
            s.Status,
            s.SuggestedBy.DisplayName,
            s.CreatedAt,
            s.ReviewedAt,
            s.RejectionReason,
            s.Place == null ? null : s.Place.Slug));
}
