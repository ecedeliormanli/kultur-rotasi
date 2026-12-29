using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;

namespace KulturRotasi.IntegrationTests.Infrastructure;

/// <summary>
/// Starts a real SQL Server in Docker (Testcontainers), points the API at it,
/// and lets the API migrate and seed it on startup. One container is shared by all tests.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin_12345";

    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();

    public async Task InitializeAsync() => await _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _database.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.UseSetting("Database:MigrateAndSeedOnStartup", "true");
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-0123456789abcdef");
        builder.UseSetting("Auth:SeedAdmin:Email", AdminEmail);
        builder.UseSetting("Auth:SeedAdmin:Password", AdminPassword);
        // Tests register many users from the same client; the limit itself is tested separately
        builder.UseSetting("RateLimiting:AuthPermitLimit", "10000");
    }
}

[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}

/// <summary>
/// Its own database for tests that add places or other shared data,
/// so the read-only tests can keep asserting exact counts of the seed data.
/// </summary>
public sealed class WritableApiFactory : ApiFactory;

[CollectionDefinition(Name)]
public sealed class WritableApiTestGroup : ICollectionFixture<WritableApiFactory>
{
    public const string Name = "WritableApi";
}
