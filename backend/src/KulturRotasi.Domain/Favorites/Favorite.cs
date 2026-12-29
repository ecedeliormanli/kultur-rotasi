namespace KulturRotasi.Domain.Favorites;

/// <summary>A place a user saved. One row per user and place.</summary>
public sealed class Favorite
{
    public int UserId { get; private set; }
    public int PlaceId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Favorite()
    {
        // Required by EF Core
    }

    public Favorite(int userId, int placeId, DateTimeOffset createdAt)
    {
        UserId = userId;
        PlaceId = placeId;
        CreatedAt = createdAt;
    }
}
