using System.Net.Mail;
using KulturRotasi.Domain.Common;

namespace KulturRotasi.Domain.Users;

/// <summary>A registered account. The password is never stored, only its salted hash.</summary>
public sealed class User
{
    public const int EmailMaxLength = 256;
    public const int DisplayNameMaxLength = 100;

    public int Id { get; private set; }

    /// <summary>Lower-case e-mail address, used to sign in. Unique.</summary>
    public string Email { get; private set; } = null!;

    public string DisplayName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private User()
    {
        // Required by EF Core
    }

    public static User Create(string email, string displayName, string passwordHash, UserRole role, DateTimeOffset createdAt)
    {
        var normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail.Length > EmailMaxLength || !MailAddress.TryCreate(normalizedEmail, out _))
        {
            throw new DomainException("A valid e-mail address is required.");
        }

        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > DisplayNameMaxLength)
        {
            throw new DomainException($"Display name is required and must be at most {DisplayNameMaxLength} characters.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.");
        }

        return new User
        {
            Email = normalizedEmail,
            DisplayName = displayName.Trim(),
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = createdAt,
        };
    }

    public bool IsAdmin => Role == UserRole.Admin;

    /// <summary>Stores a new hash, e.g. when the hashing algorithm's settings were upgraded.</summary>
    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.");
        }

        PasswordHash = passwordHash;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
