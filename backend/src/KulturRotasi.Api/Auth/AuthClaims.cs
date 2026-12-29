using System.Globalization;
using System.Security.Claims;
using KulturRotasi.Domain.Users;
using Microsoft.IdentityModel.JsonWebTokens;

namespace KulturRotasi.Api.Auth;

/// <summary>Claim names used in our tokens (short JWT names, not the long WS-Federation URIs).</summary>
public static class AuthClaims
{
    public const string Role = "role";
    public const string AdminPolicy = "Admin";

    /// <summary>Id of the signed-in user, from the token's <c>sub</c> claim.</summary>
    public static int GetUserId(this ClaimsPrincipal principal) =>
        int.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("The token has no 'sub' claim."), CultureInfo.InvariantCulture);

    public static string AdminRole => nameof(UserRole.Admin);
}
