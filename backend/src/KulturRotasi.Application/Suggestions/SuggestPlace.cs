using FluentValidation;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Domain.Common;
using KulturRotasi.Domain.Places;
using KulturRotasi.Domain.Suggestions;
using Microsoft.EntityFrameworkCore;

namespace KulturRotasi.Application.Suggestions;

/// <summary>A signed-in user suggests a new place. It waits for an admin's approval.</summary>
public sealed record SuggestPlaceCommand(
    int UserId,
    string Language,
    string Name,
    string Description,
    PlaceType Type,
    double Latitude,
    double Longitude);

public sealed class SuggestPlaceValidator : AbstractValidator<SuggestPlaceCommand>
{
    public SuggestPlaceValidator()
    {
        RuleFor(c => c.Language).Must(LanguageCode.IsSupported).WithMessage("Language must be 'tr' or 'en'.");
        RuleFor(c => c.Name).NotEmpty().MaximumLength(PlaceTranslation.NameMaxLength);
        RuleFor(c => c.Description).NotNull().MaximumLength(PlaceTranslation.DescriptionMaxLength);
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Latitude).InclusiveBetween(-90, 90);
        RuleFor(c => c.Longitude).InclusiveBetween(-180, 180);
    }
}

public sealed class SuggestPlaceHandler(IAppDbContext db, TimeProvider clock, INotificationService notifications) : ICommandHandler<SuggestPlaceCommand, SuggestionDto>
{
    public async Task<SuggestionDto> HandleAsync(SuggestPlaceCommand command, CancellationToken cancellationToken)
    {
        // Point-in-polygon: which province border contains the point? 0 means outside Türkiye.
        var point = Geo.CreatePoint(command.Latitude, command.Longitude);
        var provinceId = await db.Provinces
            .Where(p => p.Boundary.Contains(point))
            .Select(p => p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var suggestion = PlaceSuggestion.Create(
            command.UserId,
            command.Language,
            command.Name,
            command.Description,
            command.Type,
            command.Latitude,
            command.Longitude,
            provinceId,
            clock.GetUtcNow());

        db.PlaceSuggestions.Add(suggestion);
        await db.SaveChangesAsync(cancellationToken);

        var dto = await db.PlaceSuggestions.AsNoTracking()
            .Where(s => s.Id == suggestion.Id)
            .ToDtos(db.Provinces)
            .SingleAsync(cancellationToken);

        await notifications.SuggestionCreatedAsync(dto, cancellationToken);
        return dto;
    }
}
