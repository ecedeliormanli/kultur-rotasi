using FluentValidation;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Common;
using KulturRotasi.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace KulturRotasi.Application.Auth;

/// <summary>Creates a normal user account and signs it in.</summary>
public sealed record RegisterCommand(string Email, string Password, string DisplayName);

public sealed class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(c => c.Email).NotEmpty().EmailAddress().MaximumLength(User.EmailMaxLength);
        RuleFor(c => c.DisplayName).NotEmpty().MaximumLength(User.DisplayNameMaxLength);
        RuleFor(c => c.Password)
            .NotEmpty()
            .MinimumLength(PasswordRules.MinLength)
            .MaximumLength(PasswordRules.MaxLength)
            .Matches("[A-Za-z]").WithMessage("Password must contain a letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");
    }
}

public sealed class RegisterHandler(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    ITokenService tokens,
    TimeProvider clock) : ICommandHandler<RegisterCommand, AuthResultDto>
{
    public async Task<AuthResultDto> HandleAsync(RegisterCommand command, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(command.Email);
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            throw new ConflictException("This e-mail address is already registered.");
        }

        // New accounts are always normal users; admins are created by configuration only
        var user = User.Create(email, command.DisplayName, passwordHasher.Hash(command.Password), UserRole.User, clock.GetUtcNow());
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        var token = tokens.CreateToken(user);
        return new AuthResultDto(token.Token, token.ExpiresAt, UserDto.From(user));
    }
}
