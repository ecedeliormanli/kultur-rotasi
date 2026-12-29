using System.Reflection;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Infrastructure.Auth;
using KulturRotasi.Infrastructure.Caching;
using KulturRotasi.Infrastructure.Persistence;
using KulturRotasi.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KulturRotasi.Infrastructure;

public static class DependencyInjection
{
    public static readonly Assembly Assembly = typeof(DependencyInjection).Assembly;

    /// <summary>Registers the database and other external services.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.UseNetTopologySuite()));

        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<DataSeeder>();
        services.AddScoped<AdminSeeder>();

        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton(TimeProvider.System);
        services.AddAppCaching(configuration);

        return services;
    }
}
