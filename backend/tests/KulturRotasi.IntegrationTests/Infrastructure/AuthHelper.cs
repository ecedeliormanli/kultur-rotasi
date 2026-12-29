using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KulturRotasi.IntegrationTests.Api;

namespace KulturRotasi.IntegrationTests.Infrastructure;

internal static class AuthHelper
{
    /// <summary>Registers a new user with a unique e-mail and returns a client that sends its token.</summary>
    public static async Task<HttpClient> CreateUserClientAsync(this ApiFactory factory, string displayName = "Test User")
    {
        var client = factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@test.local";
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!", displayName });
        response.EnsureSuccessStatusCode();
        await UseTokenAsync(client, response);
        return client;
    }

    /// <summary>Signs in as the admin created from configuration.</summary>
    public static async Task<HttpClient> CreateAdminClientAsync(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });
        response.EnsureSuccessStatusCode();
        await UseTokenAsync(client, response);
        return client;
    }

    private static async Task UseTokenAsync(HttpClient client, HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options))!;
}
