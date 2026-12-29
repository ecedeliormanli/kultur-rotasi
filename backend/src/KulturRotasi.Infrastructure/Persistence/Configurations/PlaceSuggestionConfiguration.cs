using KulturRotasi.Domain.Places;
using KulturRotasi.Domain.Provinces;
using KulturRotasi.Domain.Suggestions;
using KulturRotasi.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KulturRotasi.Infrastructure.Persistence.Configurations;

internal sealed class PlaceSuggestionConfiguration : IEntityTypeConfiguration<PlaceSuggestion>
{
    public void Configure(EntityTypeBuilder<PlaceSuggestion> builder)
    {
        builder.ToTable("PlaceSuggestions");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.LanguageCode).HasMaxLength(2).IsUnicode(false);
        builder.Property(s => s.Name).HasMaxLength(PlaceTranslation.NameMaxLength).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(PlaceTranslation.DescriptionMaxLength);
        builder.Property(s => s.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.RejectionReason).HasMaxLength(PlaceSuggestion.ReasonMaxLength);
        builder.Property(s => s.Location).HasColumnType("geography").IsRequired();

        builder.HasOne(s => s.SuggestedBy)
            .WithMany()
            .HasForeignKey(s => s.SuggestedById)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.ReviewedById)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Province>()
            .WithMany()
            .HasForeignKey(s => s.ProvinceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Place)
            .WithMany()
            .HasForeignKey(s => s.PlaceId)
            .OnDelete(DeleteBehavior.SetNull);

        // The admin screen lists by status
        builder.HasIndex(s => s.Status);

        builder.Ignore(s => s.Latitude);
        builder.Ignore(s => s.Longitude);
    }
}
