using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;
using Testcontainers.Redis;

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

    public virtual async Task InitializeAsync() => await _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        await DisposeContainersAsync();
    }

    protected virtual Task DisposeContainersAsync() => Task.CompletedTask;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.UseSetting("Database:MigrateAndSeedOnStartup", "true");
        // No Redis by default (in-process cache only); WritableApiFactory starts a real one
        builder.UseSetting("ConnectionStrings:Redis", "");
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
/// Also runs Redis, so caching and the SignalR backplane are tested against the real thing.
/// </summary>
public sealed class WritableApiFactory : ApiFactory
{
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();

    public override async Task InitializeAsync()
    {
        await Task.WhenAll(base.InitializeAsync(), _redis.StartAsync());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
    }

    protected override async Task DisposeContainersAsync() => await _redis.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class WritableApiTestGroup : ICollectionFixture<WritableApiFactory>
{
    public const string Name = "WritableApi";
}
