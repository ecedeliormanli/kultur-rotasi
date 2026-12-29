using System.Net.Http.Json;
using System.Text.Json;
using KulturRotasi.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace KulturRotasi.IntegrationTests.Api;

/// <summary>SignalR notifications and the Redis-backed cache.</summary>
[Collection(WritableApiTestGroup.Name)]
public sealed class NotificationsAndCacheTests(WritableApiFactory factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Admin_hears_about_new_suggestions_and_the_author_hears_the_decision()
    {
        var user = await factory.CreateUserClientAsync("Zeynep");
        var admin = await factory.CreateAdminClientAsync();

        await using var adminHub = await ConnectAsync(admin);
        await using var userHub = await ConnectAsync(user);

        var created = new TaskCompletionSource<JsonElement>();
        var reviewed = new TaskCompletionSource<JsonElement>();
        adminHub.On<JsonElement>("suggestionCreated", s => created.TrySetResult(s));
        userHub.On<JsonElement>("suggestionReviewed", s => reviewed.TrySetResult(s));

        var response = await user.PostAsJsonAsync("/api/suggestions", new
        {
            name = "Bildirim Testi",
            type = "Monument",
            latitude = 39.9334,
            longitude = 32.8597,
        });
        var id = (await response.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        var adminEvent = await created.Task.WaitAsync(Timeout);
        Assert.Equal(id, adminEvent.GetProperty("id").GetInt32());
        Assert.Equal("Zeynep", adminEvent.GetProperty("suggestedBy").GetString());

        await admin.PostAsJsonAsync($"/api/admin/suggestions/{id}/reject", new { reason = "Test" });

        var userEvent = await reviewed.Task.WaitAsync(Timeout);
        Assert.Equal(id, userEvent.GetProperty("id").GetInt32());
        Assert.Equal("Rejected", userEvent.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Hub_refuses_connections_without_a_token()
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/notifications"), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            })
            .Build();

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync());
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, error.StatusCode);
    }

    [Fact]
    public async Task Cached_province_counts_are_refreshed_when_a_place_is_approved()
    {
        var user = await factory.CreateUserClientAsync();
        var admin = await factory.CreateAdminClientAsync();

        // Mardin (47); first call fills the cache, second is served from it
        var before = await PlaceCountAsync(user, 47);
        Assert.Equal(before, await PlaceCountAsync(user, 47));

        var created = await user.PostAsJsonAsync("/api/suggestions", new
        {
            name = "Dara Antik Kenti",
            type = "ArchaeologicalSite",
            latitude = 37.1767,
            longitude = 40.9497,
        });
        var id = (await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();
        (await admin.PostAsync($"/api/admin/suggestions/{id}/approve", null)).EnsureSuccessStatusCode();

        Assert.Equal(before + 1, await PlaceCountAsync(user, 47));
    }

    [Fact]
    public async Task Readiness_includes_redis()
    {
        var report = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/health/ready");

        var redis = Assert.Single(report.GetProperty("checks").EnumerateArray(), c => c.GetProperty("name").GetString() == "redis");
        Assert.Equal("Healthy", redis.GetProperty("status").GetString());
    }

    private static async Task<int> PlaceCountAsync(HttpClient client, int plateCode)
    {
        var provinces = await client.GetFromJsonAsync<JsonElement>("/api/provinces");
        return provinces.EnumerateArray().Single(p => p.GetProperty("plateCode").GetInt32() == plateCode).GetProperty("placeCount").GetInt32();
    }

    private async Task<HubConnection> ConnectAsync(HttpClient client)
    {
        var token = client.DefaultRequestHeaders.Authorization!.Parameter;
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/notifications"), options =>
            {
                // The in-memory test server has no real sockets; long polling goes through its HTTP handler
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult(token);
            })
            .Build();

        await connection.StartAsync();
        return connection;
    }
}
