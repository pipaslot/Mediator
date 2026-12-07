using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Pipaslot.Mediator.Middlewares;

namespace Demo.Client.MediatorMiddlewares;

/// <summary>
/// Cancel mediator action when navigation was changed
/// </summary>
public class CancellationOnNavigationMediatorMiddleware(NavigationManager navigation) : IMediatorMiddleware, IDisposable
{
    private IDisposable? _registration;
    private CancellationTokenSource _cancellationTokenSource = new();

    /// <summary>
    /// Start watching the navigation. Call it from an interactive component only, because prerendering
    /// and static SSR do not support location changing handlers.
    /// </summary>
    public void WatchNavigation()
    {
        _registration ??= navigation.RegisterLocationChangingHandler(OnLocationChanging);
    }

    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        if (context.CancellationToken == CancellationToken.None)
        {
            context.SetCancellationToken(_cancellationTokenSource.Token);
        }

        await next(context);
    }

    private ValueTask OnLocationChanging(LocationChangingContext context)
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource = new CancellationTokenSource();
        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        _registration?.Dispose();
    }
}
