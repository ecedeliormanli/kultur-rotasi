using KulturRotasi.Domain.Users;

namespace KulturRotasi.Application.Auth;

public sealed record UserDto(int Id, string Email, string DisplayName, UserRole Role)
{
    public static UserDto From(User user) => new(user.Id, user.Email, user.DisplayName, user.Role);
}

/// <summary>Returned after sign-in or registration. Send <see cref="AccessToken"/> as <c>Authorization: Bearer ...</c>.</summary>
public sealed record AuthResultDto(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);

internal static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 128;
}
