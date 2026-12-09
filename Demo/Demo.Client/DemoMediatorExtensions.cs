using Demo.Client.MediatorMiddlewares;
using Demo.Contracts;
using Demo.Contracts.Tickets;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Http;
using Pipaslot.Mediator.Middlewares;

namespace Demo.Client;

public static class DemoMediatorExtensions
{
    /// <summary>
    /// The HTTP client of the mediator endpoint. The browser and every other caller of the endpoint (tests) share it,
    /// so that they agree with the server on the contract: the endpoint, the serializer settings, the trusted result
    /// types and the CSRF header.
    /// </summary>
    public static IMediatorConfigurator AddDemoMediatorClient(this IServiceCollection services)
    {
        return services.AddMediatorClient(o =>
            {
                o.Endpoint = Constants.CustomMediatorUrl;
                o.IgnoreReadOnlyProperties = true;
                o.AddContextAccessor = false; // Reduce overhead per every mediator call
                // CSRF protection: the server rejects POST requests without this header
                o.SendClientHeader = true;
                // Deserialize only known types. Result types of the actions are trusted automatically, but not
                // the implementations of interfaces nested in them, like the items of the ticket timeline.
                o.AddCredibleResultAssemblyOf<IHttpGetAllowed>();
            })
            .AddActionsFromAssemblyOf<IHttpGetAllowed>()
            // A cancelled HTTP call is expected, not an unexpected error
            .AddExceptionHandler<OperationCanceledExceptionHandler>();
    }

    /// <summary>
    /// Middlewares serving the UI. They run in the browser for WebAssembly, and on the server for prerendering
    /// and InteractiveServer, so every one of them must keep its state per scope (per user).
    /// </summary>
    /// <param name="configurator">Mediator configuration of the client or the server.</param>
    /// <param name="isLongLivedScope">
    /// Tells whether the current scope serves many calls of one user (a circuit), so that caching authorization
    /// results pays off. Omit it in the browser, where the scope lives as long as the application. A server HTTP request
    /// has its own scope, caching there only costs memory.
    /// </param>
    public static IMediatorConfigurator AddDemoUiMediatorFeatures(this IMediatorConfigurator configurator,
        Func<IServiceProvider, bool>? isLongLivedScope = null)
    {
        configurator
            .AddPipelineForAuthorizationRequest(p => p.UseWhen((_, services) => isLongLivedScope?.Invoke(services) ?? true,
                s => s.Use<AuthCacheMediatorMiddleware>()))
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
