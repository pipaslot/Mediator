using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// A successful call travels the real HTTP transport end to end: the handler exists only on the server, so the client
/// gets its result only if serialization, the HTTP request, the server pipeline and response deserialization all work.
/// Failure scenarios over the same transport live in their own classes in this folder.
/// </summary>
public class RoundTripTests
{
    [Fact]
    public async Task Execute_ServerHandlerReturnsResult_ClientReceivesResult()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new Ping("hello"));

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal(new Pong("hello"), response.Result);
    }

    [Fact]
    public async Task ExecuteUnhandled_ServerHandlerReturnsResult_ClientReceivesResult()
    {
        await using var host = await StartHost();

        var result = await host.Client.ExecuteUnhandled(new Ping("hello"));

        Assert.Equal(new Pong("hello"), result);
    }

    [Fact]
    public async Task Dispatch_ServerHandlerSucceeds_ClientReceivesSuccess()
    {
        await using var host = await StartHost();

        var response = await host.Client.Dispatch(new Notify("hello"));

        Assert.True(response.Success, response.GetErrorMessage());
    }

    private static Task<MediatorTestHost> StartHost()
    {
        return MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(Ping), typeof(Notify)])
                .AddHandlers([typeof(PingHandler), typeof(NotifyHandler)]),
            client: c => c.AddActions([typeof(Ping), typeof(Notify)]));
    }

    private record Ping(string Text) : IRequest<Pong>;

    private record Pong(string Text);

    private record Notify(string Text) : IMessage;

    private class PingHandler : IRequestHandler<Ping, Pong>
    {
        public Task<Pong> Handle(Ping action, CancellationToken cancellationToken) => Task.FromResult(new Pong(action.Text));
    }

    private class NotifyHandler : IMessageHandler<Notify>
    {
        public Task Handle(Notify action, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
