using KulturRotasi.Domain.Common;
using KulturRotasi.Domain.Places;
using KulturRotasi.Domain.Suggestions;
using KulturRotasi.Domain.Users;

namespace KulturRotasi.UnitTests.Domain;

public class SuggestionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 10, 0, 0, TimeSpan.Zero);

    private static PlaceSuggestion NewSuggestion() =>
        PlaceSuggestion.Create(1, "tr", "Göbekli Tepe", "Neolitik tapınak", PlaceType.ArchaeologicalSite, 37.2233, 38.9224, 63, Now);

    [Fact]
    public void Approving_creates_a_place_with_the_suggested_text()
    {
        var suggestion = NewSuggestion();

        var place = suggestion.Approve(adminId: 9, "gobekli-tepe", Now);

        Assert.Equal(SuggestionStatus.Approved, suggestion.Status);
        Assert.Equal(9, suggestion.ReviewedById);
        Assert.Equal("gobekli-tepe", place.Slug);
        Assert.Equal(63, place.ProvinceId);
        Assert.Equal("Göbekli Tepe", place.GetTranslation("tr")!.Name);
        Assert.Equal(37.2233, place.Latitude);
    }

    [Fact]
    public void A_reviewed_suggestion_cannot_be_reviewed_again()
    {
        var suggestion = NewSuggestion();
        suggestion.Reject(9, "Kopya", Now);

        Assert.Throws<DomainException>(() => suggestion.Approve(9, "x", Now));
        Assert.Throws<DomainException>(() => suggestion.Reject(9, "Again", Now));
    }

    [Fact]
    public void Rejecting_needs_a_reason()
    {
        Assert.Throws<DomainException>(() => NewSuggestion().Reject(9, "  ", Now));
    }

    [Fact]
    public void Location_outside_turkiye_is_rejected()
    {
        // The handler passes province 0 when no border contains the point
        Assert.Throws<DomainException>(() =>
            PlaceSuggestion.Create(1, "en", "Acropolis", "", PlaceType.ArchaeologicalSite, 37.97, 23.72, 0, Now));
    }

    [Theory]
    [InlineData("Göbekli Tepe", "gobekli-tepe")]
    [InlineData("İshak Paşa Sarayı", "ishak-pasa-sarayi")]
    [InlineData("  Çatalhöyük -- Neolitik Kenti! ", "catalhoyuk-neolitik-kenti")]
    [InlineData("Ağrı Dağı", "agri-dagi")]
    public void Slug_is_ascii_and_url_friendly(string name, string expected)
    {
        Assert.Equal(expected, Slug.From(name));
    }

    [Fact]
    public void User_email_is_normalized_and_validated()
    {
        var user = User.Create("  Ece@Example.COM ", "Ece", "hash", UserRole.User, Now);

        Assert.Equal("ece@example.com", user.Email);
        Assert.Equal(UserRole.User, user.Role);
        Assert.Throws<DomainException>(() => User.Create("not-an-email", "Ece", "hash", UserRole.User, Now));
    }
}
