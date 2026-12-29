using KulturRotasi.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace KulturRotasi.Application.Auth;

/// <summary>The signed-in user's account. Null if the account no longer exists.</summary>
public sealed record GetCurrentUserQuery(int UserId);

public sealed class GetCurrentUserHandler(IAppDbContext db) : IQueryHandler<GetCurrentUserQuery, UserDto?>
{
    public async Task<UserDto?> HandleAsync(GetCurrentUserQuery query, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .Where(u => u.Id == query.UserId)
            .Select(u => new UserDto(u.Id, u.Email, u.DisplayName, u.Role))
            .SingleOrDefaultAsync(cancellationToken);
}
