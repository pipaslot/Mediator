using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Http.Configuration;
using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Fixtures;

/// <summary>
/// Runs a real client-server pair in one process: an in-memory ASP.NET Core server with <c>AddMediatorServer</c> +
/// <c>UseMediator</c>, and a client service provider with <c>AddMediatorClient</c> whose <see cref="HttpClient"/> talks to that
/// server. Unlike the fake-context tests, a call goes through the whole transport: client serialization, HTTP, server
/// deserialization and credible checks, the server pipeline, and the client-side response deserialization.
/// </summary>
/// <remarks>
/// Both sides register exactly the actions and handlers a test passes, never an assembly scan, so a test can also
/// configure the two sides differently to reproduce a client/server mismatch.
/// </remarks>
internal sealed class MediatorTestHost : IAsyncDisposable
{
    private readonly WebApplication _server;
    private readonly ServiceProvider _clientServices;
    private readonly AsyncServiceScope _clientScope;

    private MediatorTestHost(WebApplication server, ServiceProvider clientServices)
    {
        _server = server;
        _clientServices = clientServices;
        _clientScope = clientServices.CreateAsyncScope();
    }

    /// <summary>Client-side mediator sending every action over HTTP to the in-memory server.</summary>
    public IMediator Client => _clientScope.ServiceProvider.GetRequiredService<IMediator>();

    /// <summary>Formats the GET URL of an action the same way as the client, for links the browser follows on its own.</summary>
    public IMediatorUrlFormatter ClientUrlFormatter => _clientScope.ServiceProvider.GetRequiredService<IMediatorUrlFormatter>();

    /// <summary>Plain HTTP client for requests a mediator client would never send (malformed bodies, unknown types).</summary>
    public HttpClient CreateHttpClient() => _server.GetTestClient();

    /// <summary>
    /// Starts the server and builds the client.
    /// </summary>
    /// <param name="server">Actions, handlers and middlewares registered on the server.</param>
    /// <param name="client">Actions (and credible result types) registered on the client.</param>
    /// <param name="serverOptions">Optional server option overrides.</param>
    /// <param name="clientOptions">Optional client option overrides.</param>
    /// <param name="serverServices">Optional extra server services, e.g. dependencies of a handler.</param>
    /// <param name="serverPipeline">Optional ASP.NET Core middlewares running before <c>UseMediator</c>, e.g. to simulate host behavior.</param>
    public static async Task<MediatorTestHost> Start(
        Action<IMediatorConfigurator> server,
        Action<IMediatorConfigurator> client,
        Action<ServerMediatorOptions>? serverOptions = null,
        Action<ClientMediatorOptions>? clientOptions = null,
        Action<IServiceCollection>? serverServices = null,
        Action<IApplicationBuilder>? serverPipeline = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        server(builder.Services.AddMediatorServer(o => serverOptions?.Invoke(o)));
        serverServices?.Invoke(builder.Services);

        var app = builder.Build();
        serverPipeline?.Invoke(app);
        app.UseMediator(checkMatchingHandlers: true);
        await app.StartAsync().ConfigureAwait(false);

        var clientCollection = new ServiceCollection();
        clientCollection.AddLogging();
        clientCollection.AddSingleton(app.GetTestClient());
        client(clientCollection.AddMediatorClient(o => clientOptions?.Invoke(o)));

        return new MediatorTestHost(app, clientCollection.BuildServiceProvider());
    }

    public async ValueTask DisposeAsync()
    {
        await _clientScope.DisposeAsync().ConfigureAwait(false);
        await _clientServices.DisposeAsync().ConfigureAwait(false);
        await _server.DisposeAsync().ConfigureAwait(false);
    }
}
