using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// <c>IgnoreReadOnlyProperties</c> is configured per side. A result type exposing a get-only property set through its
/// constructor round-trips with the default options, but when the server ignores read-only properties it never writes
/// the value, so the client binds the constructor parameter to its default.
/// </summary>
public class SerializerOptionsMismatchTests
{
    [Fact]
    public async Task Execute_DefaultOptions_GetOnlyResultPropertyRoundTrips()
    {
        await using var host = await StartHost(serverIgnoresReadOnly: false);

        var response = await host.Client.Execute(new GetTicket());

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal("T-1", response.Result.Code);
    }

    [Fact]
    public async Task Execute_ServerIgnoresReadOnlyProperties_GetOnlyResultPropertyArrivesAsDefault()
    {
        await using var host = await StartHost(serverIgnoresReadOnly: true);

        var response = await host.Client.Execute(new GetTicket());

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Null(response.Result.Code);
    }

    private static Task<MediatorTestHost> StartHost(bool serverIgnoresReadOnly)
    {
        return MediatorTestHost.Start(
            server: s => s.AddActions([typeof(GetTicket)]).AddHandlers([typeof(GetTicketHandler)]),
            client: c => c.AddActions([typeof(GetTicket)]),
            serverOptions: o => o.IgnoreReadOnlyProperties = serverIgnoresReadOnly);
    }

    private record GetTicket : IRequest<TicketDto>;

    private class TicketDto(string code)
    {
        public string Code { get; } = code;
    }

    private class GetTicketHandler : IRequestHandler<GetTicket, TicketDto>
    {
        public Task<TicketDto> Handle(GetTicket action, CancellationToken cancellationToken) => Task.FromResult(new TicketDto("T-1"));
    }
}
