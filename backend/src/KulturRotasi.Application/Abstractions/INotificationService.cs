using KulturRotasi.Application.Suggestions;

namespace KulturRotasi.Application.Abstractions;

/// <summary>
/// Pushes events to connected browsers. Implemented with SignalR in the API layer, so use cases
/// do not know about hubs or WebSockets. Sending is best effort: a failure never undoes the change.
/// </summary>
public interface INotificationService
{
    /// <summary>Tells every connected admin that a new suggestion is waiting.</summary>
    Task SuggestionCreatedAsync(SuggestionDto suggestion, CancellationToken cancellationToken);

    /// <summary>Tells the user who made the suggestion that it was approved or rejected.</summary>
    Task SuggestionReviewedAsync(int userId, SuggestionDto suggestion, CancellationToken cancellationToken);
}
