using KulturRotasi.Api.Auth;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KulturRotasi.Api.Controllers;

/// <summary>Registration and sign-in. Both return a JWT to send as <c>Authorization: Bearer ...</c>.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    /// <summary>Creates a user account (role User) and signs it in.</summary>
    [HttpPost("register")]
    [EnableRateLimiting(AuthSetup.AuthRateLimit)]
    [ProducesResponseType<AuthResultDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResultDto>> Register(
        [FromServices] ICommandHandler<RegisterCommand, AuthResultDto> handler,
        RegisterCommand command,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return CreatedAtAction(nameof(Me), result);
    }

    /// <summary>Signs in with e-mail and password.</summary>
    [HttpPost("login")]
    [EnableRateLimiting(AuthSetup.AuthRateLimit)]
    [ProducesResponseType<AuthResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResultDto>> Login(
        [FromServices] ICommandHandler<LoginCommand, AuthResultDto?> handler,
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return result is null
            ? Problem(title: "E-mail or password is wrong.", statusCode: StatusCodes.Status401Unauthorized)
            : Ok(result);
    }

    /// <summary>The signed-in user.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Me(
        [FromServices] IQueryHandler<GetCurrentUserQuery, UserDto?> handler,
        CancellationToken cancellationToken)
    {
        var user = await handler.HandleAsync(new GetCurrentUserQuery(User.GetUserId()), cancellationToken);
        return user is null ? Unauthorized() : Ok(user);
    }
}
