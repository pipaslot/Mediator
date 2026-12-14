using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Middlewares;
using System.Collections.Concurrent;

namespace Demo.Client.MediatorMiddlewares;

/// <summary>
/// Caches authorization results of the UI per user (scope) until the identity changes. Registered only for scopes
/// serving many calls: the browser and a circuit. A server HTTP request lives in its own scope, where the cache
/// would never be hit.
/// <para>
/// The key is the action itself, compared by <see cref="object.Equals(object)"/>. A hash code alone is not a key: two
/// different actions with the same hash code would share one authorization result. Only an action with value equality
/// (a record) is ever answered from the cache, a class without overridden <c>Equals</c> is evaluated every time.
/// </para>
/// </summary>
public class AuthCacheMediatorMiddleware : IMediatorMiddleware, IDisposable
{
    /// <summary>
    /// The scope of a circuit or of the browser lives as long as the user works with the application. The cache starts
    /// over once it reaches this size, so that browsing many records does not grow it without a limit.
    /// </summary>
    public const int MaxEntries = 1000;

    private readonly ConcurrentDictionary<IMediatorAction, AuthorizeRequestResponse> _cache = new();
    private readonly AuthenticationStateProvider _authenticationStateProvider;
    private readonly ILogger<AuthCacheMediatorMiddleware> _logger;

    public AuthCacheMediatorMiddleware(AuthenticationStateProvider authenticationStateProvider, ILogger<AuthCacheMediatorMiddleware> logger)
    {
        _authenticationStateProvider = authenticationStateProvider;
        _logger = logger;
        _authenticationStateProvider.AuthenticationStateChanged += ClearCache;
    }

    public void Dispose()
    {
        _authenticationStateProvider.AuthenticationStateChanged -= ClearCache;
    }

    public void ClearCache(Task<AuthenticationState> authState)
    {
        _cache.Clear();
    }

    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        if (context.Action is not AuthorizeRequest { Action: { } action })
        {
            await next(context);
            return;
        }

        if (_cache.TryGetValue(action, out var cached))
        {
            context.AddResult(cached);
            context.Status = ExecutionStatus.Succeeded;
            _logger.LogDebug("Authorization of {Action} was loaded from cache.", action.GetType().FullName);
            return;
        }

        await next(context);
        var toBeCached = context.Results.OfType<AuthorizeRequestResponse>().FirstOrDefault();
        if (toBeCached is { IsIdentityStatic: true })
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }

            _cache.TryAdd(action, toBeCached);
        }
    }
}
