using Demo.Contracts.Tickets;
using Demo.Server.Tests.TestInfrastructure;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Tests.Application.Handlers.Tickets;

/// <summary>
/// An agent reads the queue over HTTP. Each row carries the permit for the assign button, computed by the same rules that
/// <c>TicketAssignCommandHandler</c> enforces, so the button and the command agree without a call per row.
/// </summary>
public class TicketQueueQueryHandlerTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Execute_NewTicket_CanAssignIsEnabled()
    {
        var ticketId = await CreateTicket();
        await using var agent = host.CreateClient(Users.Agent);

        var queue = await agent.Mediator.ExecuteUnhandled(new TicketQueueQuery());

        Assert.Equal(PermitStatus.Enabled, queue.Single(t => t.Id == ticketId).CanAssign.Status);
    }

    [Fact]
    public async Task Execute_AssignedTicket_CanAssignIsUnavailableWithReason()
    {
        var ticketId = await CreateTicket();
        await using var agent = host.CreateClient(Users.Agent);
        await agent.Mediator.DispatchUnhandled(new TicketAssignCommand(ticketId));

        var queue = await agent.Mediator.ExecuteUnhandled(new TicketQueueQuery());

        var permit = queue.Single(t => t.Id == ticketId).CanAssign;
        Assert.Equal(PermitStatus.Unavailable, permit.Status);
        Assert.Contains("already assigned", permit.Reason);
    }

    private async Task<int> CreateTicket()
    {
        await using var customer = host.CreateClient(Users.Customer);
        return await customer.CreateTicket("Queue permit");
    }
}
