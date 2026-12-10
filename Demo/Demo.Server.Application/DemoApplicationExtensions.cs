using Demo.Contracts.Tickets;
using Demo.Server.Application.Handlers.Tickets;
using Demo.Server.Application.Infrastructure.Identity;
using Demo.Server.Application.Infrastructure.Tickets;
using Demo.Server.Application.MediatorExceptionHandlers;
using Demo.Server.Application.MediatorMiddlewares;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Configuration;

namespace Demo.Server.Application;

/// <summary>
/// The only public surface of the application layer. Handlers and the services they call are internal, so the host and
/// its components can reach them only through <see cref="IMediator"/>, which authorizes every call. A service checks no
/// permissions, so a component calling it directly would bypass the authorization; here it does not compile.
/// </summary>
public static class DemoApplicationExtensions
{
    /// <summary>
    /// Registers the handlers of the application and the exception handlers of its own exceptions
    /// </summary>
    public static IMediatorConfigurator AddDemoApplication(this IMediatorConfigurator mediator) => mediator
        .AddHandlersFromAssemblyOf<TicketCreateCommandHandler>()
        .AddExceptionHandler<TicketConflictExceptionHandler>();

    /// <summary>
    /// Records every successful <see cref="ITicketCommand"/> into the history of the ticket
    /// </summary>
    public static IMiddlewareRegistrator UseTicketAudit(this IMiddlewareRegistrator mediator) =>
        mediator.UseWhenAction<ITicketCommand>(s => s.Use<AuditMiddleware>());

    /// <summary>
    /// Registers the services called by the handlers: data access, the current user and the external systems
    /// </summary>
    public static IServiceCollection AddDemoApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<TicketStore>();
        services.AddSingleton<IVendorHelpdeskClient, VendorHelpdeskClient>();
        services.AddSingleton<ICustomerNotifier, CustomerNotifier>();
        services.AddScoped<CurrentUser>();
        return services;
    }
}
