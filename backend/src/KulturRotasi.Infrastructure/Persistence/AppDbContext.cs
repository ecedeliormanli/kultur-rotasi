using KulturRotasi.Application.Abstractions;
using KulturRotasi.Domain.Favorites;
using KulturRotasi.Domain.Places;
using KulturRotasi.Domain.Provinces;
using KulturRotasi.Domain.Routes;
using KulturRotasi.Domain.Suggestions;
using KulturRotasi.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace KulturRotasi.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Place> Places => Set<Place>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<User> Users => Set<User>();
    public DbSet<PlaceSuggestion> PlaceSuggestions => Set<PlaceSuggestion>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<TravelRoute> Routes => Set<TravelRoute>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Picks up every IEntityTypeConfiguration<T> in this assembly (Configurations/ folder)
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
