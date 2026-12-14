using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Demo.Contracts;

public static class ContractValidatorServiceCollectionExtensions
{
    /// <summary>
    /// Registers every validator of this assembly. Called by the server, which validates every action in its pipeline,
    /// and by the browser, whose forms validate the same rules before anything is sent.
    /// <para>
    /// A bare rule like <c>RuleFor(x => x.Title).NotEmpty()</c> needs no <c>.WithMessage(...)</c>: the
    /// <c>{PropertyName}</c> of the built-in message is taken from the <see cref="DisplayAttribute"/> of the property,
    /// the same text the form shows as the label.
    /// </para>
    /// </summary>
    public static IServiceCollection AddContractValidators(this IServiceCollection services)
    {
        ValidatorOptions.Global.DisplayNameResolver = (_, member, _) =>
            member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? member?.Name;

        var registrations =
            from type in typeof(ContractValidatorServiceCollectionExtensions).Assembly.GetTypes()
            where !type.IsAbstract && !type.IsInterface
            from serviceType in type.GetInterfaces()
            where serviceType.IsGenericType && serviceType.GetGenericTypeDefinition() == typeof(IValidator<>)
            select (serviceType, implementationType: type);

        foreach (var (serviceType, implementationType) in registrations)
        {
            services.AddScoped(serviceType, implementationType);
        }

        return services;
    }
}
