namespace KulturRotasi.Domain.Users;

public enum UserRole
{
    /// <summary>Can suggest places, keep favourites and build routes.</summary>
    User = 1,

    /// <summary>Can also approve or reject suggested places.</summary>
    Admin = 2,
}
