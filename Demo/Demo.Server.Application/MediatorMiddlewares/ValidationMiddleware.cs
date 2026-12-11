using System.Collections;
using System.Reflection;
using FluentValidation;
using Pipaslot.Mediator.Middlewares;

namespace Demo.Server.Application.MediatorMiddlewares;

/// <summary>
/// Validates the dispatched action and every Demo-owned object reachable from it (e.g. a command carrying an upload DTO)
/// with the FluentValidation validator registered for its type. There is no opt-in marker: a type without a registered
/// <see cref="IValidator{T}"/> is skipped. Validation in the browser can always be bypassed, so this is the authoritative check.
/// </summary>
internal sealed class ValidationMiddleware(IServiceProvider services) : IMediatorMiddleware
{
    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        var failure = await Validate(context.Action, new HashSet<object>(ReferenceEqualityComparer.Instance), context.CancellationToken);
        if (failure is not null)
        {
            // Recorded, not thrown: Dispatch/Execute translate it through ValidationExceptionHandler into messages of
            // the response, ExecuteUnhandled callers get the ValidationException back. The handler is never reached.
            context.AddException(failure);
            return;
        }

        await next(context);
    }

    private async Task<ValidationException?> Validate(object? instance, HashSet<object> visited, CancellationToken cancellationToken)
    {
        // Reference equality, because records compare by value and two equal DTOs must both be validated
        if (instance is null || !visited.Add(instance))
        {
            return null;
        }

        var type = instance.GetType();
        if (services.GetService(typeof(IValidator<>).MakeGenericType(type)) is IValidator validator)
        {
            var result = await validator.ValidateAsync(new ValidationContext<object>(instance), cancellationToken);
            if (!result.IsValid)
            {
                return new ValidationException(result.Errors);
            }
        }

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            if (typeof(IEnumerable).IsAssignableFrom(property.PropertyType) && property.PropertyType != typeof(string))
            {
                // The element type is checked first, so that e.g. a byte[] is not walked byte by byte
                var elementType = GetElementType(property.PropertyType);
                if (elementType is null || !IsOwnType(elementType) || property.GetValue(instance) is not IEnumerable items)
                {
                    continue;
                }

                foreach (var item in items)
                {
                    if (await Validate(item, visited, cancellationToken) is { } itemFailure)
                    {
                        return itemFailure;
                    }
                }
            }
            else if (IsOwnType(property.PropertyType) && await Validate(property.GetValue(instance), visited, cancellationToken) is { } propertyFailure)
            {
                return propertyFailure;
            }
        }

        return null;
    }

    // Only the Demo's own DTOs and actions are walked, never framework types like Stream or CancellationToken
    private static bool IsOwnType(Type type) => type.Namespace?.StartsWith("Demo.", StringComparison.Ordinal) == true;

    private static Type? GetElementType(Type collectionType)
    {
        if (collectionType.IsArray)
        {
            return collectionType.GetElementType();
        }

        return collectionType.GetInterfaces().Prepend(collectionType)
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            .Select(i => i.GetGenericArguments()[0])
            .FirstOrDefault();
    }
}
