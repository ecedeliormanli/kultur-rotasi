using KulturRotasi.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace KulturRotasi.Api.Notifications;

/// <summary>
/// Real-time channel to the browser (WebSockets, with Server-Sent Events / long polling as fallbacks).
/// The server only pushes; clients listen for <c>suggestionCreated</c> (admins) and <c>suggestionReviewed</c> (the author).
/// </summary>
[Authorize]
public sealed class NotificationsHub : Hub
{
    public const string Path = "/hubs/notifications";
    public const string AdminsGroup = "admins";

    public override async Task OnConnectedAsync()
    {
        if (Context.User?.IsInRole(AuthClaims.AdminRole) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup);
        }

        await base.OnConnectedAsync();
    }
}

/// <summary>SignalR addresses users by the token's <c>sub</c> claim (our user id).</summary>
public sealed class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User.FindFirst(Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames.Sub)?.Value;
}
