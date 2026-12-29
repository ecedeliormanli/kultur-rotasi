using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KulturRotasi.IntegrationTests.Infrastructure;

namespace KulturRotasi.IntegrationTests.Api;

/// <summary>Favourites and trip routes of a signed-in user.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class FavoritesAndRoutesTests(ApiFactory factory)
{
    [Fact]
    public async Task Favourites_can_be_added_listed_and_removed()
    {
        var user = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await user.PutAsync("/api/me/favorites/ephesus", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.PutAsync("/api/me/favorites/ephesus", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.PutAsync("/api/me/favorites/anitkabir", null)).StatusCode);

        var favorites = await user.GetFromJsonAsync<JsonElement>("/api/me/favorites");
        Assert.Equal(["anitkabir", "ephesus"], favorites.EnumerateArray().Select(f => f.GetProperty("slug").GetString()));

        await user.DeleteAsync("/api/me/favorites/ephesus");
        favorites = await user.GetFromJsonAsync<JsonElement>("/api/me/favorites");
        Assert.Equal("anitkabir", Assert.Single(favorites.EnumerateArray()).GetProperty("slug").GetString());
    }

    [Fact]
    public async Task Favourite_of_an_unknown_place_is_not_found()
    {
        var user = await factory.CreateUserClientAsync();

        var response = await user.PutAsync("/api/me/favorites/atlantis", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Favourites_are_private_to_each_user()
    {
        var ayse = await factory.CreateUserClientAsync();
        var ali = await factory.CreateUserClientAsync();
        await ayse.PutAsync("/api/me/favorites/troy", null);

        var alisFavorites = await ali.GetFromJsonAsync<JsonElement>("/api/me/favorites");

        Assert.Equal(0, alisFavorites.GetArrayLength());
    }

    [Fact]
    public async Task Route_has_leg_distances_and_can_be_optimized()
    {
        var user = await factory.CreateUserClientAsync();

        var created = await user.PostAsJsonAsync("/api/routes", new
        {
            name = "Ege turu",
            placeSlugs = new[] { "ephesus", "hagia-sophia", "pergamon", "troy" },
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var route = await created.ReadAsync<JsonElement>();
        var id = route.GetProperty("id").GetInt32();
        var originalKm = route.GetProperty("totalDistanceKm").GetDouble();

        var stops = route.GetProperty("stops").EnumerateArray().ToList();
        Assert.Equal(0, stops[0].GetProperty("distanceFromPreviousKm").GetDouble());
        // Ephesus → Hagia Sophia is roughly 340 km in a straight line
        Assert.InRange(stops[1].GetProperty("distanceFromPreviousKm").GetDouble(), 300, 400);

        var optimized = await (await user.PostAsync($"/api/routes/{id}/optimize", null)).ReadAsync<JsonElement>();
        Assert.Equal(
            ["ephesus", "pergamon", "troy", "hagia-sophia"],
            optimized.GetProperty("stops").EnumerateArray().Select(s => s.GetProperty("place").GetProperty("slug").GetString()));
        Assert.True(optimized.GetProperty("totalDistanceKm").GetDouble() < originalKm);

        var list = await user.GetFromJsonAsync<JsonElement>("/api/routes");
        var summary = Assert.Single(list.EnumerateArray());
        Assert.Equal(4, summary.GetProperty("stopCount").GetInt32());
        Assert.Equal(optimized.GetProperty("totalDistanceKm").GetDouble(), summary.GetProperty("totalDistanceKm").GetDouble());
    }

    [Fact]
    public async Task Route_can_be_updated_exported_as_geojson_and_deleted()
    {
        var user = await factory.CreateUserClientAsync();
        var created = await user.PostAsJsonAsync("/api/routes", new { name = "Ankara", placeSlugs = new[] { "anitkabir", "museum-of-anatolian-civilizations" } });
        var id = (await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        var updated = await user.PutAsJsonAsync($"/api/routes/{id}", new
        {
            name = "Ankara ve Hattuşa",
            placeSlugs = new[] { "museum-of-anatolian-civilizations", "anitkabir", "hattusa" },
        });
        updated.EnsureSuccessStatusCode();
        Assert.Equal("Ankara ve Hattuşa", (await updated.ReadAsync<JsonElement>()).GetProperty("name").GetString());

        var geoJson = await user.GetAsync($"/api/routes/{id}/geojson");
        Assert.Equal("application/geo+json", geoJson.Content.Headers.ContentType?.MediaType);
        var features = (await geoJson.ReadAsync<JsonElement>()).GetProperty("features").EnumerateArray().ToList();
        Assert.Equal(4, features.Count);
        Assert.Equal("LineString", features[0].GetProperty("geometry").GetProperty("type").GetString());
        Assert.Equal(3, features[0].GetProperty("geometry").GetProperty("coordinates").GetArrayLength());

        Assert.Equal(HttpStatusCode.NoContent, (await user.DeleteAsync($"/api/routes/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await user.GetAsync($"/api/routes/{id}")).StatusCode);
    }

    [Fact]
    public async Task Another_users_route_is_not_found()
    {
        var owner = await factory.CreateUserClientAsync();
        var other = await factory.CreateUserClientAsync();
        var created = await owner.PostAsJsonAsync("/api/routes", new { name = "Benim", placeSlugs = new[] { "troy", "pergamon" } });
        var id = (await created.ReadAsync<JsonElement>()).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/routes/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/routes/{id}")).StatusCode);
    }

    [Theory]
    [InlineData(new[] { "troy" }, HttpStatusCode.BadRequest)]
    [InlineData(new[] { "troy", "troy" }, HttpStatusCode.BadRequest)]
    [InlineData(new[] { "troy", "atlantis" }, HttpStatusCode.NotFound)]
    public async Task Invalid_routes_are_rejected(string[] slugs, HttpStatusCode expected)
    {
        var user = await factory.CreateUserClientAsync();

        var response = await user.PostAsJsonAsync("/api/routes", new { name = "X", placeSlugs = slugs });

        Assert.Equal(expected, response.StatusCode);
    }
}
