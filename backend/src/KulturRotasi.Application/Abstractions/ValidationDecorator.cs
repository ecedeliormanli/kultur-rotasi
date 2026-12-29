using FluentValidation;

namespace KulturRotasi.Application.Abstractions;

/// <summary>
/// Wraps every query handler and runs the query's validators first (decorator pattern).
/// Invalid input never reaches the handler; the API turns the exception into a 400 response.
/// </summary>
public sealed class ValidationDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResult>
{
    public async Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken)
    {
        await validators.ValidateOrThrowAsync(query, cancellationToken);
        return await inner.HandleAsync(query, cancellationToken);
    }
}

/// <summary>The same for command handlers.</summary>
public sealed class CommandValidationDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResult>
{
    public async Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        await validators.ValidateOrThrowAsync(command, cancellationToken);
        return await inner.HandleAsync(command, cancellationToken);
    }
}

internal static class ValidatorExtensions
{
    public static async Task ValidateOrThrowAsync<T>(this IEnumerable<IValidator<T>> validators, T request, CancellationToken cancellationToken)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }
}
