using System.Globalization;
using KulturRotasi.Application.Abstractions;
using KulturRotasi.Application.Suggestions;
using Microsoft.AspNetCore.SignalR;

namespace KulturRotasi.Api.Notifications;

internal sealed partial class SignalRNotificationService(
    IHubContext<NotificationsHub> hub,
    ILogger<SignalRNotificationService> logger) : INotificationService
{
    public Task SuggestionCreatedAsync(SuggestionDto suggestion, CancellationToken cancellationToken) =>
        SendAsync(hub.Clients.Group(NotificationsHub.AdminsGroup), "suggestionCreated", suggestion, cancellationToken);

    public Task SuggestionReviewedAsync(int userId, SuggestionDto suggestion, CancellationToken cancellationToken) =>
        SendAsync(hub.Clients.User(userId.ToString(CultureInfo.InvariantCulture)), "suggestionReviewed", suggestion, cancellationToken);

    private async Task SendAsync(IClientProxy clients, string method, SuggestionDto suggestion, CancellationToken cancellationToken)
    {
        try
        {
            await clients.SendAsync(method, suggestion, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The change is already saved; a lost notification must not turn it into an error
            LogSendFailed(exception, method, suggestion.Id);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not send {Method} for suggestion {SuggestionId}")]
    private partial void LogSendFailed(Exception exception, string method, int suggestionId);
}
