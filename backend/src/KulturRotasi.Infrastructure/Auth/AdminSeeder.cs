using KulturRotasi.Application.Abstractions;
using KulturRotasi.Domain.Users;
using KulturRotasi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace KulturRotasi.Infrastructure.Auth;

/// <summary>
/// Creates the first admin account from configuration (<c>Auth:SeedAdmin:Email</c> and <c>:Password</c>).
/// Registration only creates normal users, so this is the only way to get an admin.
/// </summary>
public sealed partial class AdminSeeder(
    AppDbContext db,
    IPasswordHasher passwordHasher,
    IConfiguration configuration,
    TimeProvider clock,
    ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var email = configuration["Auth:SeedAdmin:Email"];
        var password = configuration["Auth:SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var normalized = User.NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.Email == normalized, cancellationToken))
        {
            return;
        }

        db.Users.Add(User.Create(normalized, "Admin", passwordHasher.Hash(password), UserRole.Admin, clock.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        LogAdminCreated(normalized);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Created admin account {Email}")]
    private partial void LogAdminCreated(string email);
}
