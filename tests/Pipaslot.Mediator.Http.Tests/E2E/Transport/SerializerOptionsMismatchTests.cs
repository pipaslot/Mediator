using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// The server sets <c>IgnoreReadOnlyProperties</c> and returns DTOs with a get-only property bound through the
/// constructor. A top-level result is written by the mediator's own result writer, which keeps such properties anyway,
/// while a nested DTO is written by System.Text.Json with the configured options, so its value never reaches the client.
/// </summary>
public class SerializerOptionsMismatchTests
{
    [Fact]
    public async Task Execute_DefaultOptions_NestedGetOnlyPropertyRoundTrips()
    {
        await using var host = await StartHost(serverIgnoresReadOnly: false);

        var response = await host.Client.Execute(new GetTicketDetail());

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal("T-1", response.Result.Ticket.Code);
    }

    [Fact]
    public async Task Execute_ServerIgnoresReadOnlyProperties_TopLevelGetOnlyPropertyStillArrives()
    {
        await using var host = await StartHost(serverIgnoresReadOnly: true);

        var response = await host.Client.Execute(new GetTicket());

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal("T-1", response.Result.Code);
    }

    [Fact]
    public async Task Execute_ServerIgnoresReadOnlyProperties_NestedGetOnlyPropertyArrivesAsDefault()
    {
        await using var host = await StartHost(serverIgnoresReadOnly: true);

        var response = await host.Client.Execute(new GetTicketDetail());

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Null(response.Result.Ticket.Code);
    }

    private static Task<MediatorTestHost> StartHost(bool serverIgnoresReadOnly)
    {
        return MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(GetTicket), typeof(GetTicketDetail)])
                .AddHandlers([typeof(GetTicketHandler), typeof(GetTicketDetailHandler)]),
            client: c => c.AddActions([typeof(GetTicket), typeof(GetTicketDetail)]),
            serverOptions: o => o.IgnoreReadOnlyProperties = serverIgnoresReadOnly);
    }

    private record GetTicket : IRequest<TicketDto>;

    private record GetTicketDetail : IRequest<TicketDetail>;

    private class TicketDto(string code)
    {
        public string Code { get; } = code;
    }

    private record TicketDetail(TicketDto Ticket);

    private class GetTicketHandler : IRequestHandler<GetTicket, TicketDto>
    {
        public Task<TicketDto> Handle(GetTicket action, CancellationToken cancellationToken) => Task.FromResult(new TicketDto("T-1"));
    }

    private class GetTicketDetailHandler : IRequestHandler<GetTicketDetail, TicketDetail>
    {
        public Task<TicketDetail> Handle(GetTicketDetail action, CancellationToken cancellationToken)
            => Task.FromResult(new TicketDetail(new TicketDto("T-1")));
    }
}
