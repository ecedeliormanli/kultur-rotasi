using KulturRotasi.Application.Abstractions;
using Microsoft.AspNetCore.Identity;
using IdentityHasher = Microsoft.AspNetCore.Identity.PasswordHasher<object>;

namespace KulturRotasi.Infrastructure.Auth;

/// <summary>
/// PBKDF2 with HMAC-SHA512, a random salt and 100,000 iterations (ASP.NET Core Identity v3 format),
/// without taking on the rest of ASP.NET Core Identity. Similar to Spring Security's Pbkdf2PasswordEncoder.
/// </summary>
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly object NoUser = new();
    private readonly IdentityHasher _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(NoUser, password);

    public PasswordCheck Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(NoUser, passwordHash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
            _ => PasswordCheck.Failed,
        };
}
