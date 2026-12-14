using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Middlewares;
using Pipaslot.Mediator.Middlewares.Features;
using Pipaslot.Mediator.Notifications;
using System;
using System.Linq;

namespace Pipaslot.Mediator;

/// <summary>
/// Shorthands for <see cref="IMiddlewareRegistrator.Use{TMiddleware}(ServiceLifetime, object[])"/> and <see cref="IMiddlewareRegistrator.UseWhen(Func{IMediatorAction, bool}, Action{IMiddlewareRegistrator})"/>:
/// middlewares with parameters, conditions on action marker types, and the middlewares shipped with the library.
/// </summary>
/// <remarks>
/// The <c>UseWhen*</c> methods add a branch to the pipeline they are called on - the surrounding middlewares still run.
/// To give a set of actions a different pipeline instead, use <see cref="MediatorConfiguratorExtensions"/>.
/// </remarks>
public static class MiddlewareRegistratorExtensions
{
    /// <summary>
    /// Register middleware in pipeline for all actions and propagate parameters to the middleware. 
    /// <para>The parameters are available in <see cref="MediatorContext.Features"/> under type <see cref="MiddlewareParametersFeature"/></para>
    /// </summary>
    /// <remarks>
    /// Registers the middleware as scoped. The same middleware type can be registered several times with different
    /// parameters, each registration seeing only its own.
    /// </remarks>
    /// <typeparam name="TMiddleware">Middleware type</typeparam>
    /// <param name="configurator">The pipeline to add the middleware to</param>
    /// <param name="parameters">Parameters passed to <see cref="MediatorContext.Features"/> right before middleware execution and available under type <see cref="MiddlewareParametersFeature"/></param>
    public static IMiddlewareRegistrator UseWithParameters<TMiddleware>(this IMiddlewareRegistrator configurator, params object[] parameters)
        where TMiddleware : IMediatorMiddleware
    {
        return configurator.Use<TMiddleware>(ServiceLifetime.Scoped, parameters);
    }

    /// <summary>
    /// Register middleware in pipeline for all actions. 
    /// <para>The parameters are available in <see cref="MediatorContext.Features"/> under type <see cref="MiddlewareParametersFeature"/></para>
    /// </summary>
    /// <typeparam name="TMiddleware">Middleware type</typeparam>
    /// <param name="configurator">The pipeline to add the middleware to</param>
    /// <param name="setupDependencies">Additional dependencies registered with middleware</param>
    /// <param name="parameters">Parameters passed to <see cref="MediatorContext.Features"/> right before middleware execution and available under type <see cref="MiddlewareParametersFeature"/></param>
    public static IMiddlewareRegistrator UseWithParameters<TMiddleware>(this IMiddlewareRegistrator configurator,
        Action<IServiceCollection> setupDependencies, params object[] parameters) where TMiddleware : IMediatorMiddleware
    {
        return configurator.Use<TMiddleware>(setupDependencies, ServiceLifetime.Scoped, parameters);
    }

    /// <summary>
    /// Register middleware applied only for actions passing the condition.
    /// </summary>
    /// <remarks>
    /// The condition is evaluated on every execution - keep it cheap, typically a type check.
    /// </remarks>
    public static IMiddlewareRegistrator UseWhen<TMiddleware>(this IMiddlewareRegistrator configurator, Func<IMediatorAction, bool> condition)
        where TMiddleware : IMediatorMiddleware
    {
        return configurator.UseWhen(condition, m => m.Use<TMiddleware>());
    }

    #region UseWhenAction

    /// <summary>
    /// Register <typeparamref name="TMiddleware"/> applied only for actions implementing <typeparamref name="TActionMarker"/>.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenAction<TActionMarker, TMiddleware>(this IMiddlewareRegistrator configurator)
        where TMiddleware : IMediatorMiddleware
    {
        return configurator.UseWhenAction<TActionMarker>(m => m.Use<TMiddleware>());
    }

    /// <summary>
    /// Register action-specific middlewares applied only for actions implementing <typeparamref name="TActionMarker"/>.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenAction<TActionMarker>(this IMiddlewareRegistrator configurator,
        Action<IMiddlewareRegistrator> subMiddlewares)
    {
        return configurator.UseWhenAction(typeof(TActionMarker), subMiddlewares);
    }

    /// <summary>
    /// Register action-specific middlewares applied only for actions assignable to <paramref name="action"/> - the action
    /// type itself, or a marker interface or base class the actions share.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenAction(this IMiddlewareRegistrator configurator, Type action,
        Action<IMiddlewareRegistrator> subMiddlewares)
    {
        return configurator.UseWhen(a => action.IsAssignableFrom(a.GetType()), subMiddlewares);
    }

    #endregion

    #region UseWhenActions

    /// <summary>
    /// Register action-specific middlewares applied only for actions implementing <typeparamref name="TActionMarker1"/> or
    /// <typeparamref name="TActionMarker2"/>.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenActions<TActionMarker1, TActionMarker2>(this IMiddlewareRegistrator configurator,
        Action<IMiddlewareRegistrator> subMiddlewares)
    {
        return configurator.UseWhenActions([typeof(TActionMarker1), typeof(TActionMarker2)], subMiddlewares);
    }

    /// <summary>
    /// Register action-specific middlewares applied only for actions implementing any of <typeparamref name="TActionMarker1"/>,
    /// <typeparamref name="TActionMarker2"/> or <typeparamref name="TActionMarker3"/>.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenActions<TActionMarker1, TActionMarker2, TActionMarker3>(this IMiddlewareRegistrator configurator,
        Action<IMiddlewareRegistrator> subMiddlewares)
    {
        return configurator.UseWhenActions([typeof(TActionMarker1), typeof(TActionMarker2), typeof(TActionMarker3)], subMiddlewares);
    }

    /// <summary>
    /// Register action-specific middlewares applied only for actions assignable to any of <paramref name="actionMarkers"/>.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenActions(this IMiddlewareRegistrator configurator, Type[] actionMarkers,
        Action<IMiddlewareRegistrator> subMiddlewares)
    {
        return configurator.UseWhen(action => actionMarkers.Any(t => t.IsAssignableFrom(action.GetType())), subMiddlewares);
    }

    #endregion

    #region UseWhenNotAction

    /// <summary>
    /// Register <typeparamref name="TMiddleware"/> applied only for actions not implementing <typeparamref name="TActionMarker"/>.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenNotAction<TActionMarker, TMiddleware>(this IMiddlewareRegistrator configurator)
        where TMiddleware : IMediatorMiddleware
    {
        return configurator.UseWhenNotAction<TActionMarker>(m => m.Use<TMiddleware>());
    }

    /// <summary>
    /// Register action-specific middlewares applied only for actions not-implementing <typeparamref name="TActionMarker"/>.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenNotAction<TActionMarker>(this IMiddlewareRegistrator configurator,
        Action<IMiddlewareRegistrator> subMiddlewares)
    {
        return configurator.UseWhenNotAction(typeof(TActionMarker), subMiddlewares);
    }

    /// <summary>
    /// Register action-specific middlewares applied only for actions not assignable to <paramref name="action"/>.
    /// </summary>
    public static IMiddlewareRegistrator UseWhenNotAction(this IMiddlewareRegistrator configurator, Type action,
        Action<IMiddlewareRegistrator> subMiddlewares)
    {
        return configurator.UseWhen(a => action.IsAssignableFrom(a.GetType()) == false, subMiddlewares);
    }

    #endregion

    #region UseWhenRootCall

    /// <summary>
    /// Register middlewares applied only to the root call, the outermost mediator call. A call made from a handler or
    /// a middleware of another call (<see cref="MediatorContext.IsNested"/>) skips them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For a middleware which belongs to the boundary of the application rather than to every action: a UI concern such
    /// as cancellation on navigation or a loading indicator, which must not stop or report a nested call running inside
    /// a command. A middleware which reads <see cref="MediatorContext.IsNested"/> itself needs no branch.
    /// </para>
    /// <para>
    /// Nesting is tracked by <see cref="IMediatorContextAccessor"/>. Without it (<c>AddMediator(addContextAccessor: false)</c>,
    /// or the HTTP client without its <c>AddContextAccessor</c> option) every call is a root call, the same as for
    /// <see cref="MediatorContext.IsNested"/>.
    /// </para>
    /// </remarks>
    /// <param name="configurator">The pipeline to add the branch to</param>
    /// <param name="subMiddlewares">Middlewares applied to root calls</param>
    public static IMiddlewareRegistrator UseWhenRootCall(this IMiddlewareRegistrator configurator, Action<IMiddlewareRegistrator> subMiddlewares)
    {
        return configurator.UseWhen((_, services) => IsRootCall(services), subMiddlewares);
    }

    /// <summary>
    /// Register a middleware applied only to the root call, the outermost mediator call. A call made from a handler or
    /// a middleware of another call (<see cref="MediatorContext.IsNested"/>) skips it.
    /// </summary>
    /// <remarks>
    /// Shorthand for <see cref="UseWhenRootCall(IMiddlewareRegistrator, Action{IMiddlewareRegistrator})"/> with a single
    /// scoped middleware.
    /// </remarks>
    /// <typeparam name="TMiddleware">Middleware type</typeparam>
    /// <param name="configurator">The pipeline to add the middleware to</param>
    public static IMiddlewareRegistrator UseWhenRootCall<TMiddleware>(this IMiddlewareRegistrator configurator)
        where TMiddleware : IMediatorMiddleware
    {
        return configurator.UseWhenRootCall(m => m.Use<TMiddleware>());
    }

    private static bool IsRootCall(IServiceProvider services)
    {
        // The context of the running call is already on the stack when the pipeline is collected
        return services.GetService<IMediatorContextAccessor>() switch
        {
            null => true,
            MediatorContextAccessor accessor => accessor.Depth <= 1,
            var accessor => accessor.ContextStack.Count <= 1
        };
    }

    #endregion

    /// <summary>
    /// Register <see cref="HandlerExecutionMiddleware"/>, which runs the action's handlers and never calls the rest of the
    /// pipeline.
    /// </summary>
    /// <remarks>
    /// The mediator always ends the pipeline by running the handlers through the registered
    /// <see cref="IExecutionMiddleware"/>, so this is needed only to run handlers earlier - typically inside a
    /// <c>UseWhen*</c> branch, for actions that have to be handled locally on an HTTP client whose execution middleware
    /// would otherwise send them to the server.
    /// </remarks>
    public static IMiddlewareRegistrator UseHandlerExecution(this IMiddlewareRegistrator config)
    {
        return config.Use<HandlerExecutionMiddleware>();
    }

    /// <summary>
    /// Track actions processed by middleware through exposed events <see cref="ActionEventsMiddleware.ActionStarted"/>, <see cref="ActionEventsMiddleware.ProcessingStarted"/>, <see cref="ActionEventsMiddleware.ProcessingCompleted"/> and <see cref="ActionEventsMiddleware.ActionCompleted"/>
    /// </summary>
    /// <remarks>
    /// <para>
    /// Registered as a singleton, so the events cover every action of the application - subscribe by injecting
    /// <see cref="ActionEventsMiddleware"/>. Typically used on a client to drive a global loading indicator.
    /// </para>
    /// <para>
    /// Use it only where the application serves a single user, such as Blazor WebAssembly or a desktop application. On a
    /// server (Blazor Server, the InteractiveServer render mode, prerendering) all users share the one instance: events
    /// raised by one user's actions reach the subscribers of every other user, including the actions in the event
    /// arguments, and <see cref="ActionEventsMiddleware.ProcessingStarted"/> and
    /// <see cref="ActionEventsMiddleware.ProcessingCompleted"/> follow the running actions of all users together.
    /// </para>
    /// <para>
    /// There, register <c>Use&lt;ActionEventsMiddleware&gt;()</c> instead of this method. It is scoped, giving every
    /// circuit and every request its own events. The same applies to configuration shared by a WebAssembly client and
    /// its prerendering server. Registering the middleware with both lifetimes throws.
    /// </para>
    /// </remarks>
    public static IMiddlewareRegistrator UseActionEvents(this IMiddlewareRegistrator config)
    {
        return config.Use<ActionEventsMiddleware>(ServiceLifetime.Singleton);
    }

    /// <summary>
    /// Register <see cref="NotificationReceiverMiddleware"/>, which passes the notifications in the results of every
    /// action to the subscribers of <see cref="INotificationReceiver.NotificationReceived"/>.
    /// </summary>
    /// <remarks>
    /// It may run for nested calls too: only the root call raises, so a notification of a nested call is raised once and
    /// one with <see cref="Notification.StopPropagation"/> is not raised. No <c>UseWhen</c> limiting it to root calls is needed.
    /// </remarks>
    public static IMiddlewareRegistrator UseNotificationReceiver(this IMiddlewareRegistrator config)
    {
        return config.Use<NotificationReceiverMiddleware>();
    }

    /// <summary>
    /// Register <see cref="AuthorizationMiddleware"/>, which evaluates the authorization policies of the action and its
    /// handlers and throws <see cref="AuthorizationException"/> unless they allow access.
    /// </summary>
    /// <remarks>
    /// Registered as a singleton. Place it before the middlewares that should not run for an unauthorized call.
    /// </remarks>
    public static IMiddlewareRegistrator UseAuthorization(this IMiddlewareRegistrator config)
    {
        return config.Use<AuthorizationMiddleware>(ServiceLifetime.Singleton);
    }

    /// <summary>
    /// Register <see cref="DirectCallProtectionMiddleware"/>, which fails an action called as the outermost mediator call
    /// with <see cref="MediatorException.CreateForForbidenDirectCall"/> - for actions that may only be called from
    /// another handler or middleware.
    /// </summary>
    /// <remarks>
    /// Usually registered inside a <c>UseWhen*</c> branch for the protected actions only.
    /// </remarks>
    public static IMiddlewareRegistrator UseDirectCallProtection(this IMiddlewareRegistrator config)
    {
        return config.Use<DirectCallProtectionMiddleware>();
    }
}