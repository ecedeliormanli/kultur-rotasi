using FluentValidation;

namespace KulturRotasi.Application.Abstractions;

/// <summary>Runs the command's validators before the handler, like <see cref="ValidationDecorator{TQuery,TResult}"/> does for queries.</summary>
public sealed class CommandValidationDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResult>
{
    public async Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(command, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        return await inner.HandleAsync(command, cancellationToken);
    }
}
