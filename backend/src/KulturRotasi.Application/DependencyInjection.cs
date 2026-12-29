using System.Reflection;
using FluentValidation;
using KulturRotasi.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace KulturRotasi.Application;

public static class DependencyInjection
{
    public static readonly Assembly Assembly = typeof(DependencyInjection).Assembly;

    /// <summary>Registers every query and command handler (wrapped in validation) and every validator in this assembly.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(Assembly);

        Register(services, typeof(IQueryHandler<,>), typeof(ValidationDecorator<,>));
        Register(services, typeof(ICommandHandler<,>), typeof(CommandValidationDecorator<,>));

        return services;
    }

    private static void Register(IServiceCollection services, Type handlerInterface, Type decoratorType)
    {
        var handlers = Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericType: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterface)
                .Select(contract => (Implementation: type, Contract: contract)));

        foreach (var (implementation, contract) in handlers)
        {
            // Asking for the interface returns the handler wrapped in the validation decorator
            var decorator = decoratorType.MakeGenericType(contract.GetGenericArguments());
            services.AddScoped(implementation);
            services.AddScoped(contract, provider =>
                ActivatorUtilities.CreateInstance(provider, decorator, provider.GetRequiredService(implementation)));
        }
    }
}
