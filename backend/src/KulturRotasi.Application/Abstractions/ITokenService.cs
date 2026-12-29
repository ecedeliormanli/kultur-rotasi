using KulturRotasi.Domain.Users;

namespace KulturRotasi.Application.Abstractions;

/// <summary>Issues signed access tokens (JWT) for a signed-in user.</summary>
public interface ITokenService
{
    AccessToken CreateToken(User user);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
