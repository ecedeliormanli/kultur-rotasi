using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KulturRotasi.IntegrationTests.Infrastructure;

namespace KulturRotasi.IntegrationTests.Api;

/// <summary>Suggest a place → admin approves or rejects → approved place appears in the public API.</summary>
[Collection(WritableApiTestGroup.Name)]
public sealed class SuggestionTests(WritableApiFactory factory)
{
    [Fact]
    public async Task Approved_suggestion_becomes_a_place()
    {
        var user = await factory.CreateUserClientAsync("Mehmet");
        var admin = await factory.CreateAdminClientAsync();
        var name = $"Test Müzesi {Guid.NewGuid():N}"[..20];

        // A point in Kayseri: the province is found from the border polygons
        var created = await user.PostAsJsonAsync("/api/suggestions", new
        {
            name,
            description = "Deneme",
            type = "Museum",
            latitude = 38.7205,
            longitude = 35.4826,
            language = "tr",
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var suggestion = await created.ReadAsync<JsonElement>();
        Assert.Equal("Pending", suggestion.GetProperty("status").GetString());
        Assert.Equal(38, suggestion.GetProperty("provinceId").GetInt32());
        Assert.Equal("Kayseri", suggestion.GetProperty("provinceName").GetString());
        Assert.Equal("Mehmet", suggestion.GetProperty("suggestedBy").GetString());

        var pending = await admin.GetFromJsonAsync<JsonElement>("/api/admin/suggestions?status=Pending");
        var id = suggestion.GetProperty("id").GetInt32();
        Assert.Contains(pending.EnumerateArray(), s => s.GetProperty("id").GetInt32() == id);

        var approved = await admin.PostAsync($"/api/admin/suggestions/{id}/approve", null);
        approved.EnsureSuccessStatusCode();
        var result = await approved.ReadAsync<JsonElement>();
        Assert.Equal("Approved", result.GetProperty("status").GetString());
        var slug = result.GetProperty("placeSlug").GetString();
        Assert.StartsWith("test-muzesi-", slug, StringComparison.Ordinal);

        var place = await user.GetFromJsonAsync<JsonElement>($"/api/places/{slug}");
        Assert.Equal(name, place.GetProperty("name").GetString());
        Assert.Equal(38, place.GetProperty("provinceId").GetInt32());

        // Approving twice is not allowed
        var again = await admin.PostAsync($"/api/admin/suggestions/{id}/approve", null);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Rejected_suggestion_shows_the_reason_to_the_user()
    {
        var user = await factory.CreateUserClientAsync();
        var admin = await factory.CreateAdminClientAsync();

        var created = await user.PostAsJsonAsync("/api/suggestions", new
        {
            name = "Aynı yer",
            type = "Monument",
            latitude = 41.0086,
            longitude = 28.9802,
        });
        var id = (await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        var noReason = await admin.PostAsJsonAsync($"/api/admin/suggestions/{id}/reject", new { reason = "" });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        var rejected = await admin.PostAsJsonAsync($"/api/admin/suggestions/{id}/reject", new { reason = "Zaten haritada var." });
        rejected.EnsureSuccessStatusCode();

        var mine = await user.GetFromJsonAsync<JsonElement>("/api/suggestions/mine");
        var item = Assert.Single(mine.EnumerateArray());
        Assert.Equal("Rejected", item.GetProperty("status").GetString());
        Assert.Equal("Zaten haritada var.", item.GetProperty("rejectionReason").GetString());
    }

    [Fact]
    public async Task Point_outside_turkiye_is_rejected()
    {
        var user = await factory.CreateUserClientAsync();

        // Athens
        var response = await user.PostAsJsonAsync("/api/suggestions", new
        {
            name = "Akropolis",
            type = "ArchaeologicalSite",
            latitude = 37.9715,
            longitude = 23.7257,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_suggestion_is_not_found()
    {
        var admin = await factory.CreateAdminClientAsync();

        var response = await admin.PostAsync("/api/admin/suggestions/999999/approve", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
