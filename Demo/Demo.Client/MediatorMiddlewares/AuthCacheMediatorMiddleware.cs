using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Middlewares;
using System.Collections.Concurrent;

namespace Demo.Client.MediatorMiddlewares;

/// <summary>
/// Caches authorization results of the UI per user (scope) until the identity changes. Useful in the browser and in
/// a circuit, where one scope serves many calls. A server HTTP request lives in its own scope, so there it only
/// passes the call through.
/// </summary>
public class AuthCacheMediatorMiddleware : IMediatorMiddleware, IDisposable
{
    private readonly ConcurrentDictionary<string, AuthorizeRequestResponse> _cache = new();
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
        if (context.Action is AuthorizeRequest authRequest && authRequest.Action != null)
        {
            var actionName = authRequest.Action.GetType().FullName ?? throw new Exception("Can not get action name");
            var cacheKey = $"{actionName}##{authRequest.Action.GetHashCode()}";
            if (_cache.TryGetValue(cacheKey, out var cached))
            {
                context.AddResult(cached);
                context.Status = ExecutionStatus.Succeeded;
                _logger.LogDebug("Authorization of {Action} was loaded from cache.", cacheKey);
            }
            else
            {
                await next(context);
                var toBeCached = context.Results
                    .Where(r => r is AuthorizeRequestResponse)
                    .Cast<AuthorizeRequestResponse>()
                    .FirstOrDefault();
                if (toBeCached != null && toBeCached.IsIdentityStatic)
                {
                    _cache.TryAdd(cacheKey, toBeCached);
                }
            }
        }
        else
        {
            await next(context);
        }
    }
}