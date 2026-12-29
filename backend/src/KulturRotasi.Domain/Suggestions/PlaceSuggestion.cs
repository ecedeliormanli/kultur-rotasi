using KulturRotasi.Domain.Common;
using KulturRotasi.Domain.Places;
using KulturRotasi.Domain.Users;
using NetTopologySuite.Geometries;

namespace KulturRotasi.Domain.Suggestions;

/// <summary>
/// A place suggested by a user. It stays out of the map until an admin approves it;
/// approving creates a real <see cref="Place"/>.
/// </summary>
public sealed class PlaceSuggestion
{
    public const int ReasonMaxLength = 500;

    public int Id { get; private set; }

    public int SuggestedById { get; private set; }
    public User SuggestedBy { get; private set; } = null!;

    /// <summary>Language the name and description are written in.</summary>
    public string LanguageCode { get; private set; } = null!;

    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public PlaceType Type { get; private set; }
    public Point Location { get; private set; } = null!;

    /// <summary>Province that contains <see cref="Location"/>, found with a spatial query.</summary>
    public int ProvinceId { get; private set; }

    public SuggestionStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public int? ReviewedById { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    /// <summary>The place created when the suggestion was approved.</summary>
    public int? PlaceId { get; private set; }
    public Place? Place { get; private set; }

    public double Latitude => Location.Y;
    public double Longitude => Location.X;

    private PlaceSuggestion()
    {
        // Required by EF Core
    }

    public static PlaceSuggestion Create(
        int suggestedById,
        string languageCode,
        string name,
        string description,
        PlaceType type,
        double latitude,
        double longitude,
        int provinceId,
        DateTimeOffset createdAt)
    {
        if (!Common.LanguageCode.IsSupported(languageCode))
        {
            throw new DomainException($"Language '{languageCode}' is not supported.");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > PlaceTranslation.NameMaxLength)
        {
            throw new DomainException($"Name is required and must be at most {PlaceTranslation.NameMaxLength} characters.");
        }

        if (description.Length > PlaceTranslation.DescriptionMaxLength)
        {
            throw new DomainException($"Description must be at most {PlaceTranslation.DescriptionMaxLength} characters.");
        }

        if (!Enum.IsDefined(type))
        {
            throw new DomainException("Unknown place type.");
        }

        if (!Provinces.Province.IsValidPlateCode(provinceId))
        {
            throw new DomainException("The location must be inside Türkiye.");
        }

        return new PlaceSuggestion
        {
            SuggestedById = suggestedById,
            LanguageCode = languageCode,
            Name = name.Trim(),
            Description = description.Trim(),
            Type = type,
            Location = Geo.CreatePoint(latitude, longitude),
            ProvinceId = provinceId,
            Status = SuggestionStatus.Pending,
            CreatedAt = createdAt,
        };
    }

    /// <summary>Creates the place on the map. Only a pending suggestion can be approved.</summary>
    /// <param name="slug">A slug that is not used by another place yet.</param>
    public Place Approve(int adminId, string slug, DateTimeOffset now)
    {
        EnsurePending();

        var place = Places.Place.Create(slug, Type, Latitude, Longitude, ProvinceId);
        place.SetTranslation(LanguageCode, Name, Description);

        Place = place;
        Status = SuggestionStatus.Approved;
        ReviewedById = adminId;
        ReviewedAt = now;
        return place;
    }

    public void Reject(int adminId, string reason, DateTimeOffset now)
    {
        EnsurePending();

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > ReasonMaxLength)
        {
            throw new DomainException($"A reason is required and must be at most {ReasonMaxLength} characters.");
        }

        Status = SuggestionStatus.Rejected;
        RejectionReason = reason.Trim();
        ReviewedById = adminId;
        ReviewedAt = now;
    }

    private void EnsurePending()
    {
        if (Status != SuggestionStatus.Pending)
        {
            throw new DomainException($"The suggestion was already {Status.ToString().ToLowerInvariant()}.");
        }
    }
}
