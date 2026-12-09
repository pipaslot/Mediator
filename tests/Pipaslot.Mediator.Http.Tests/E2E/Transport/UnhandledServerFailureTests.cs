using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// A server handler throws an exception no exception handler is registered for. The client must see a failure with the
/// generic message, never the exception's own text, through every client entry point. Failures raised by a nested call
/// are covered by <see cref="NestedFailureTests"/>.
/// </summary>
public class UnhandledServerFailureTests
{
    private const string InternalDetail = "Connection string Server=db;Password=secret";

    [Fact]
    public async Task Execute_ServerHandlerThrows_ClientReceivesGenericFailure()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new FailingRequest());

        Assert.True(response.Failure);
        Assert.Equal(Mediator.GenericErrorMessage, response.GetErrorMessage());
    }

    [Fact]
    public async Task Dispatch_ServerHandlerThrows_ClientReceivesGenericFailure()
    {
        await using var host = await StartHost();

        var response = await host.Client.Dispatch(new FailingMessage());

        Assert.True(response.Failure);
        Assert.Equal(Mediator.GenericErrorMessage, response.GetErrorMessage());
    }

    [Fact]
    public async Task ExecuteUnhandled_ServerHandlerThrows_ThrowsUnhandledErrorWithoutInternalDetail()
    {
        await using var host = await StartHost();

        var ex = await Assert.ThrowsAsync<MediatorUnhandledErrorException>(() => host.Client.ExecuteUnhandled(new FailingRequest()));

        Assert.DoesNotContain(InternalDetail, ex.Message);
    }

    [Fact]
    public async Task DispatchUnhandled_ServerHandlerThrows_ThrowsUnhandledErrorWithoutInternalDetail()
    {
        await using var host = await StartHost();

        var ex = await Assert.ThrowsAsync<MediatorUnhandledErrorException>(() => host.Client.DispatchUnhandled(new FailingMessage()));

        Assert.DoesNotContain(InternalDetail, ex.Message);
    }

    private static Task<MediatorTestHost> StartHost()
    {
        return MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(FailingRequest), typeof(FailingMessage)])
                .AddHandlers([typeof(FailingRequestHandler), typeof(FailingMessageHandler)]),
            client: c => c.AddActions([typeof(FailingRequest), typeof(FailingMessage)]));
    }

    private record FailingRequest : IRequest<string>;

    private record FailingMessage : IMessage;

    private class FailingRequestHandler : IRequestHandler<FailingRequest, string>
    {
        public Task<string> Handle(FailingRequest action, CancellationToken cancellationToken)
            => throw new InvalidOperationException(InternalDetail);
    }

    private class FailingMessageHandler : IMessageHandler<FailingMessage>
    {
        public Task Handle(FailingMessage action, CancellationToken cancellationToken)
            => throw new InvalidOperationException(InternalDetail);
    }
}
