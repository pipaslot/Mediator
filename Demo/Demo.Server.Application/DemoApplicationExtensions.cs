using Demo.Contracts;
using Demo.Contracts.Tickets;
using Demo.Server.Application.Handlers.Tickets;
using Demo.Server.Application.MediatorExceptionHandlers;
using Demo.Server.Application.MediatorMiddlewares;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Configuration;

namespace Demo.Server.Application;

/// <summary>
/// The only public surface of the application layer: everything behind <see cref="IMediator"/>, i.e. the mediator
/// pipeline, the handlers and the services they call. All of it is internal, so the host and its components reach it
/// through <see cref="IMediator"/> only, which authorizes every call. A service checks no permissions, so a component
/// calling it directly would bypass the authorization; here it does not compile.
/// </summary>
public static class DemoApplicationExtensions
{
    /// <summary>
    /// Registers the pipeline of the application (authorization, validation, audit, success notification), its handlers
    /// and the translation of its exceptions for the client.
    /// </summary>
    /// <remarks>
    /// Call it after the middlewares of the host, the success notification has to run inside the notification receiver.
    /// </remarks>
    public static IMediatorConfigurator AddDemoApplication(this IMediatorConfigurator mediator)
    {
        mediator
            .AddHandlersFromAssemblyOf<TicketCreateCommandHandler>()
            .AddExceptionHandler<OperationCanceledExceptionHandler>()
            .AddExceptionHandler<AuthorizationExceptionHandler>()
            .AddExceptionHandler<TicketConflictExceptionHandler>()
            // Other exceptions reach the client as a generic message, their detail goes to the log only.
            // Do not register LegacyExceptionMessageHandler: it would send internal exception messages to the client.
            .AddExceptionHandler<ValidationExceptionHandler>();
        mediator
            .Use<SuccessNotificationMiddleware>()
            // Authorize every call, not only the HTTP ones: in-process calls from UI components carry user input too
            .UseAuthorization()
            .Use<ValidationMiddleware>()
            .UseWhenAction<ITicketCommand>(s => s.Use<AuditMiddleware>());
        return mediator;
    }

    /// <summary>
    /// Registers the services called by the handlers and the middlewares (validators, data access, the current user, the
    /// external systems) and the background services of the application
    /// </summary>
    public static IServiceCollection AddDemoApplicationServices(this IServiceCollection services)
    {
        // Validators live in Contracts, the forms of the client validate the same rules
        services.AddContractValidators();
        services.AddSingleton<TicketStore>();
        services.AddSingleton<IVendorHelpdeskClient, VendorHelpdeskClient>();
        services.AddSingleton<ICustomerNotifier, CustomerNotifier>();
        services.AddSingleton<TicketEscalationService>();
        services.AddHostedService<TicketSlaWatcher>();
        services.AddScoped<CurrentUser>();
        return services;
    }
}
