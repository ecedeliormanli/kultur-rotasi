using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KulturRotasi.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace KulturRotasi.IntegrationTests.Api;

/// <summary>Registration, sign-in and JWT-protected endpoints.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class AuthTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Registered_user_can_sign_in_and_read_their_account()
    {
        var email = $"ayse-{Guid.NewGuid():N}@test.local";
        var register = await _client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!", displayName = "Ayşe" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email = email.ToUpperInvariant(), password = "Passw0rd!" });
        login.EnsureSuccessStatusCode();
        using var auth = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = auth.RootElement.GetProperty("accessToken").GetString();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var me = await _client.SendAsync(request);
        me.EnsureSuccessStatusCode();

        using var user = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
        Assert.Equal(email, user.RootElement.GetProperty("email").GetString());
        Assert.Equal("Ayşe", user.RootElement.GetProperty("displayName").GetString());
        Assert.Equal("User", user.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Wrong_password_and_unknown_user_get_the_same_answer()
    {
        var client = await factory.CreateUserClientAsync();
        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        var email = me.GetProperty("email").GetString();

        var wrongPassword = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = "Wrong123!" });
        var unknownUser = await _client.PostAsJsonAsync("/api/auth/login", new { email = "nobody@test.local", password = "Wrong123!" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);
        var first = await wrongPassword.Content.ReadFromJsonAsync<JsonElement>();
        var second = await unknownUser.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(first.GetProperty("title").GetString(), second.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Duplicate_email_is_a_conflict()
    {
        var email = $"dup-{Guid.NewGuid():N}@test.local";
        var first = await _client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!", displayName = "A" });
        var second = await _client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!", displayName = "B" });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Theory]
    [InlineData("not-an-email", "Passw0rd!")]
    [InlineData("weak@test.local", "short1")]
    [InlineData("weak@test.local", "onlyletters")]
    public async Task Invalid_registration_is_rejected(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new { email, password, displayName = "X" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/me")]
    [InlineData("/api/suggestions/mine")]
    [InlineData("/api/admin/suggestions")]
    public async Task Protected_endpoints_need_a_token(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        var client = await factory.CreateUserClientAsync();
        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token[..^4] + "AAAA");

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Normal_user_cannot_use_admin_endpoints()
    {
        var client = await factory.CreateUserClientAsync();

        var response = await client.GetAsync("/api/admin/suggestions");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Too_many_sign_in_attempts_are_limited()
    {
        using var limited = factory.WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:AuthPermitLimit", "3"));
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "nobody@test.local", password = "Wrong123!" });
            statuses.Add(response.StatusCode);
        }

        Assert.Equal(3, statuses.Count(s => s == HttpStatusCode.Unauthorized));
        Assert.Equal(2, statuses.Count(s => s == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task OpenApi_document_describes_the_bearer_scheme()
    {
        var document = await _client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
    }
}
