using KulturRotasi.Domain.Places;
using KulturRotasi.Domain.Routes;
using KulturRotasi.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KulturRotasi.Infrastructure.Persistence.Configurations;

internal sealed class TravelRouteConfiguration : IEntityTypeConfiguration<TravelRoute>
{
    public void Configure(EntityTypeBuilder<TravelRoute> builder)
    {
        builder.ToTable("Routes");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).HasMaxLength(TravelRoute.NameMaxLength).IsRequired();

        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(r => r.UserId);

        builder.Ignore(r => r.PlaceIds);

        // Stops belong to the route (aggregate): loaded and saved with it, deleted with it
        builder.OwnsMany(r => r.Stops, stop =>
        {
            stop.ToTable("RouteStops");
            stop.WithOwner().HasForeignKey(s => s.RouteId);
            // Surrogate key, so replacing all stops is a plain delete + insert
            stop.Property<int>("Id");
            stop.HasKey("Id");
            stop.HasOne<Place>().WithMany().HasForeignKey(s => s.PlaceId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Navigation(r => r.Stops).HasField("_stops");
    }
}
