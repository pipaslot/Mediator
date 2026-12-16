using Pipaslot.Mediator.Abstractions;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Typed delegates calling <see cref="IHandlerAuthorization{TAction}.Authorize"/> and
/// <see cref="IHandlerAuthorizationAsync{TAction}.AuthorizeAsync"/> on a handler, built once per handler and action type
/// so that authorization of every call does not look up interfaces and invoke methods by reflection.
/// </summary>
/// <remarks>
/// The typed delegate is used only when the handler implements exactly one generic authorization interface of the kind and
/// its action type accepts the dispatched action. Any other shape is invoked by name through reflection on every call,
/// so that it fails or succeeds exactly as it would without the cache.
/// </remarks>
internal sealed class HandlerAuthorizationInvokers
{
    private static readonly ConcurrentDictionary<(Type Handler, Type Action), HandlerAuthorizationInvokers> Cache = new();

    private static readonly MethodInfo InvokeSyncMethod =
        typeof(HandlerAuthorizationInvokers).GetMethod(nameof(InvokeSync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo InvokeAsyncMethod =
        typeof(HandlerAuthorizationInvokers).GetMethod(nameof(InvokeAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private HandlerAuthorizationInvokers(Func<object, IMediatorAction, IPolicy?>? sync,
        Func<object, IMediatorAction, CancellationToken, Task<IPolicy?>?>? async)
    {
        Sync = sync;
        Async = async;
    }

    /// <summary>Calls the handler's synchronous authorization, or is null when the handler does not implement it.</summary>
    public Func<object, IMediatorAction, IPolicy?>? Sync { get; }

    /// <summary>Calls the handler's asynchronous authorization, or is null when the handler does not implement it.</summary>
    public Func<object, IMediatorAction, CancellationToken, Task<IPolicy?>?>? Async { get; }

    public static HandlerAuthorizationInvokers Get(Type handlerType, Type actionType)
    {
        return Cache.GetOrAdd((handlerType, actionType), static key => Create(key.Handler, key.Action));
    }

    private static HandlerAuthorizationInvokers Create(Type handlerType, Type actionType)
    {
        var genericInterfaces = handlerType
            .GetInterfaces()
            .Where(i => i.IsGenericType)
            .ToArray();
        var syncInterfaces = genericInterfaces
            .Where(i => i.GetGenericTypeDefinition() == typeof(IHandlerAuthorization<>))
            .ToArray();
        var asyncInterfaces = genericInterfaces
            .Where(i => i.GetGenericTypeDefinition() == typeof(IHandlerAuthorizationAsync<>))
            .ToArray();

        var sync = syncInterfaces.Length == 0
            ? null
            : TryGetTypedActionType(syncInterfaces, actionType) is { } syncAction
                ? (Func<object, IMediatorAction, IPolicy?>)InvokeSyncMethod
                    .MakeGenericMethod(syncAction)
                    .CreateDelegate(typeof(Func<object, IMediatorAction, IPolicy?>))
                : (handler, action) => InvokeSyncByReflection(handlerType, handler, action);

        var async = asyncInterfaces.Length == 0
            ? null
            : TryGetTypedActionType(asyncInterfaces, actionType) is { } asyncAction
                ? (Func<object, IMediatorAction, CancellationToken, Task<IPolicy?>?>)InvokeAsyncMethod
                    .MakeGenericMethod(asyncAction)
                    .CreateDelegate(typeof(Func<object, IMediatorAction, CancellationToken, Task<IPolicy?>?>))
                : (handler, action, cancellationToken) => InvokeAsyncByReflection(handlerType, handler, action, cancellationToken);

        return new HandlerAuthorizationInvokers(sync, async);
    }

    private static Type? TryGetTypedActionType(Type[] interfaces, Type actionType)
    {
        if (interfaces.Length != 1)
        {
            return null;
        }

        var interfaceActionType = interfaces[0].GetGenericArguments()[0];
        return interfaceActionType.IsAssignableFrom(actionType) ? interfaceActionType : null;
    }

    private static IPolicy? InvokeSync<TAction>(object handler, IMediatorAction action)
    {
        return ((IHandlerAuthorization<TAction>)handler).Authorize((TAction)action);
    }

    private static Task<IPolicy?>? InvokeAsync<TAction>(object handler, IMediatorAction action, CancellationToken cancellationToken)
    {
        return ((IHandlerAuthorizationAsync<TAction>)handler).AuthorizeAsync((TAction)action, cancellationToken)!;
    }

    private static IPolicy? InvokeSyncByReflection(Type handlerType, object handler, IMediatorAction action)
    {
        var method = handlerType.GetMethod(nameof(IHandlerAuthorization<IMediatorAction>.Authorize));
        return method!.Invoke(handler, [action]) as IPolicy;
    }

    private static async Task<IPolicy?> InvokeAsyncByReflection(Type handlerType, object handler, IMediatorAction action,
        CancellationToken cancellationToken)
    {
        var method = handlerType.GetMethod(nameof(IHandlerAuthorizationAsync<IMediatorAction>.AuthorizeAsync));
        var task = (Task?)method!.Invoke(handler, [action, cancellationToken])
                   ?? throw MediatorException.NullInsteadOfPolicy(handlerType.FullName ?? string.Empty);
        await task.ConfigureAwait(false);
        return task.GetType().GetProperty("Result")?.GetValue(task) as IPolicy;
    }
}
