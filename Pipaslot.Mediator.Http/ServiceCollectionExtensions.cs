using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Http.Configuration;
using Pipaslot.Mediator.Http.Internal;
using Pipaslot.Mediator.Http.Middlewares;
using Pipaslot.Mediator.Http.Serialization;
using System;
using System.Linq;

namespace Pipaslot.Mediator.Http;

/// <summary>
/// Dependency injection registration of the HTTP transport: the client (<c>AddMediatorClient</c>) and the server
/// (<c>AddMediatorServer</c>) side of the mediator.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Register Mediator sending messages and requests over HTTPClient
    /// </summary>
    /// <param name="services">Service collection</param>
    public static IMediatorConfigurator AddMediatorClient(this IServiceCollection services)
    {
        return services.AddMediatorClient<HttpClientExecutionMiddleware>(_ => { });
    }

    /// <summary>
    /// Register Mediator sending messages and requests over HTTPClient
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configure">Mediator configuration</param>
    public static IMediatorConfigurator AddMediatorClient(this IServiceCollection services, Action<ClientMediatorOptions> configure)
    {
        return services.AddMediatorClient<HttpClientExecutionMiddleware>(configure);
    }

    /// <summary>
    /// Register Custom Mediator sending messages and requests over HTTPClient
    /// </summary>
    /// <param name="services">Service collection</param>
    public static IMediatorConfigurator AddMediatorClient<THttpClientExecutionMiddleware>(this IServiceCollection services)
        where THttpClientExecutionMiddleware : HttpClientExecutionMiddleware
    {
        return services.AddMediatorClient<THttpClientExecutionMiddleware>(_ => { });
    }

    /// <summary>
    /// Register Custom Mediator sending messages and requests over HTTPClient
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configure">Mediator configuration</param>
    public static IMediatorConfigurator AddMediatorClient<THttpClientExecutionMiddleware>(this IServiceCollection services,
        Action<ClientMediatorOptions> configure) where THttpClientExecutionMiddleware : HttpClientExecutionMiddleware
    {
        var options = new ClientMediatorOptions();
        configure(options);
        services.AddSingleton(options);
        services.AddSingleton<IMediatorOptions>(options);
        if (options.DeserializeOnlyCredibleResultTypes)
        {
            services.AddSingleton<ICredibleProvider>(s =>
            {
                var pipConf = s.GetRequiredService<MediatorConfigurator>();
                return new CredibleResultProvider(pipConf, options.CredibleResultTypes, options.CredibleResultAssemblies);
            });
        }
        else
        {
            services.AddSingleton<ICredibleProvider, NopCredibleProvider>();
        }

        services.AddSingleton<IContractSerializer, Serialization.V3.JsonContractSerializer>();

        services.AddScoped<IMediatorUrlFormatter, THttpClientExecutionMiddleware>();
        return services.AddMediator<THttpClientExecutionMiddleware>(addContextAccessor: options.AddContextAccessor);
    }

    /// <summary>
    /// Configures handler sources and pipeline for handler processing.
    /// Every Request/Message is configured to have exactly one handler by default.
    /// </summary>
    /// <param name="services"></param>
    /// <returns></returns>
    public static IMediatorConfigurator AddMediatorServer(this IServiceCollection services)
    {
        return services.AddMediatorServer(_ => { });
    }

    /// <summary>
    /// Configures handler sources and pipeline for handler processing.
    /// Every Request/Message is configured to have exactly one handler by default.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configure">Mediator configuration</param>
    /// <returns></returns>
    public static IMediatorConfigurator AddMediatorServer(this IServiceCollection services, Action<ServerMediatorOptions> configure)
    {
        var options = new ServerMediatorOptions();
        configure(options);
        services.AddSingleton(options);
        services.AddSingleton<IMediatorOptions>(options);
        if (options.DeserializeOnlyCredibleActionTypes)
        {
            services.AddSingleton<ICredibleProvider>(s =>
            {
                var pipConf = s.GetRequiredService<MediatorConfigurator>();
                return new CredibleActionProvider(pipConf, options.CredibleResultTypes, options.CredibleResultAssemblies);
            });
        }
        else
        {
            services.AddSingleton<ICredibleProvider, NopCredibleProvider>();
        }

        services.AddSingleton<IContractSerializer, Serialization.V3.JsonContractSerializer>();
        
        var config = services.AddMediator(addContextAccessor: options.AddContextAccessor);

        var existingClaimPrincipalAccessors = services
            .Where(s => s.ServiceType == typeof(IClaimPrincipalAccessor)
                        && s.ImplementationType == typeof(Pipaslot.Mediator.Authorization.ClaimPrincipalAccessor))
            .ToList();
        foreach (var existingClaimPrincipalAccessor in existingClaimPrincipalAccessors)
        {
            services.Remove(existingClaimPrincipalAccessor);
        }

        services.AddSingleton<IClaimPrincipalAccessor, ClaimPrincipalAccessor>();
        // ClaimPrincipalAccessor and the direct-call detection need the current HttpContext. Without an accessor every
        // action with an authorization policy would fail at runtime, so register a fallback unless the app has its own.
        services.TryAddSingleton<IHttpContextAccessor, MediatorHttpContextAccessor>();
        services.AddSingleton<IMediatorUrlFormatter, ServerMediatorUrlFormatter>();
        return config;
    }
}