namespace KulturRotasi.Application.Abstractions;

/// <summary>Hashes and checks passwords. Implemented in Infrastructure with ASP.NET Core Identity's PBKDF2 hasher.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    PasswordCheck Verify(string passwordHash, string password);
}

public enum PasswordCheck
{
    Failed,
    Success,

    /// <summary>Correct, but hashed with older settings; the hash should be replaced.</summary>
    SuccessRehashNeeded,
}
