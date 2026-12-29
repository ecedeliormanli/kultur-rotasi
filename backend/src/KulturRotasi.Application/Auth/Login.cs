using FluentValidation;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace KulturRotasi.Application.Auth;

/// <summary>Checks e-mail and password. Returns null when they do not match.</summary>
public sealed record LoginCommand(string Email, string Password);

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(c => c.Email).NotEmpty().MaximumLength(User.EmailMaxLength);
        RuleFor(c => c.Password).NotEmpty().MaximumLength(PasswordRules.MaxLength);
    }
}

public sealed class LoginHandler(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    ITokenService tokens) : ICommandHandler<LoginCommand, AuthResultDto?>
{
    public async Task<AuthResultDto?> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(command.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

        // Same answer for "no such user" and "wrong password", so accounts cannot be discovered
        if (user is null)
        {
            return null;
        }

        var check = passwordHasher.Verify(user.PasswordHash, command.Password);
        if (check == PasswordCheck.Failed)
        {
            return null;
        }

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.ChangePasswordHash(passwordHasher.Hash(command.Password));
            await db.SaveChangesAsync(cancellationToken);
        }

        var token = tokens.CreateToken(user);
        return new AuthResultDto(token.Token, token.ExpiresAt, UserDto.From(user));
    }
}
