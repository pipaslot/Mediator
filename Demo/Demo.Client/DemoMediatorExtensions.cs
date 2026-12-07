using Demo.Client.MediatorMiddlewares;
using Demo.Contracts.Tickets;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Middlewares;

namespace Demo.Client;

public static class DemoMediatorExtensions
{
    /// <summary>
    /// Middlewares serving the UI. They run in the browser for WebAssembly, and on the server for prerendering
    /// and InteractiveServer, so every one of them must keep its state per scope (per user).
    /// </summary>
    public static IMediatorConfigurator AddDemoUiMediatorFeatures(this IMediatorConfigurator configurator)
    {
        configurator
            .AddPipelineForAuthorizationRequest(p => p.Use<AuthCacheMediatorMiddleware>())
            // Root calls only. Notifications of a nested call are propagated to its parent, so on the server they would
            // be received twice.
            .UseWhen((_, services) => IsRootCall(services), s => s.UseNotificationReceiver())
            // Root calls only. A nested request runs inside a command, which must not be stopped halfway by leaving the page.
            .UseWhen((action, services) => action is IRequest && IsRootCall(services),
                s => s.Use<CancellationOnNavigationMediatorMiddleware>())
            // The search shows its own progress with a cancel button, which the global spinner would cover.
            // Not UseActionEvents(): it registers a singleton, which on the server would be shared by all users
            // TODO: replace by UseActionEvents() once released to version 10
            .UseWhen(action => action is not TicketSearchQuery, s => s.Use<ActionEventsMiddleware>());
        return configurator;
    }

    /// <summary>
    /// The context accessor is not registered on the WebAssembly client, where no call is nested
    /// </summary>
    private static bool IsRootCall(IServiceProvider services)
    {
        return services.GetService<IMediatorContextAccessor>() is not { ContextStack.Count: > 1 };
    }
}
