using System.ComponentModel.DataAnnotations;

namespace KulturRotasi.Api.Auth;

/// <summary>Settings from the <c>Jwt</c> configuration section. The signing key must come from a secret store in production.</summary>
public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required]
    public string Issuer { get; set; } = "kultur-rotasi";

    [Required]
    public string Audience { get; set; } = "kultur-rotasi";

    /// <summary>HMAC-SHA256 key, at least 32 characters.</summary>
    [Required]
    [MinLength(32)]
    public string SigningKey { get; set; } = "";

    [Range(1, 1440)]
    public int ExpiresMinutes { get; set; } = 60;
}
