namespace KulturRotasi.Application.Abstractions;

/// <summary>
/// Handles one use case that changes data (the "C" in CQRS). Registered like query handlers,
/// so the same validation decorator runs before every command.
/// </summary>
public interface ICommandHandler<in TCommand, TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken);
}
