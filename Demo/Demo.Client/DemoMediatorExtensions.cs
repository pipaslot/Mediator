using Demo.Client.Services;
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
            .UseNotificationReceiver()
            .UseWhenAction<IRequest>(s => s.Use<CancellationOnNavigationMediatorMiddleware>())
            // Not UseActionEvents(): it registers a singleton, which on the server would be shared by all users
            .Use<ActionEventsMiddleware>();
        return configurator;
    }
}
