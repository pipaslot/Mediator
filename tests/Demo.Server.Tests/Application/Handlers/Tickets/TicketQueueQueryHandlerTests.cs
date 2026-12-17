using Demo.Contracts.Tickets;
using Demo.Server.Tests.TestInfrastructure;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Demo.Server.Tests.Application.Handlers.Tickets;

/// <summary>
/// An agent reads the queue over HTTP. Each row carries the rules of the assign button, the same rules that
/// <c>TicketAssignCommandHandler</c> enforces, so the button and the command agree without a call per row.
/// </summary>
public class TicketQueueQueryHandlerTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Execute_NewTicket_CanAssignIsAllowed()
    {
        var ticketId = await CreateTicket();
        await using var agent = host.CreateClient(Users.Agent);

        var queue = await agent.Mediator.ExecuteUnhandled(new TicketQueueQuery());

        var canAssign = queue.Single(t => t.Id == ticketId).CanAssign.GetAccess();
        Assert.Equal(AccessType.Allow, canAssign);
    }

    [Fact]
    public async Task Execute_NewTicket_CanAssignCarriesOnlyOneAllowingRule()
    {
        var ticketId = await CreateTicket();
        await using var agent = host.CreateClient(Users.Agent);

        var queue = await agent.Mediator.ExecuteUnhandled(new TicketQueueQuery());

        var rule = Assert.Single(queue.Single(t => t.Id == ticketId).CanAssign!.RulesRecursive);
        Assert.Equal(RuleOutcome.Allow, rule.Outcome);
    }

    [Fact]
    public async Task Execute_AssignedTicket_CanAssignIsUnavailableWithReason()
    {
        var ticketId = await CreateTicket();
        await using var agent = host.CreateClient(Users.Agent);
        await agent.Mediator.DispatchUnhandled(new TicketAssignCommand(ticketId));

        var queue = await agent.Mediator.ExecuteUnhandled(new TicketQueueQuery());

        var canAssign = agent.Services.GetRequiredService<IRuleSetEvaluator>().Evaluate(queue.Single(t => t.Id == ticketId).CanAssign);
        Assert.Equal(AccessType.Unavailable, canAssign.Access);
        Assert.Contains("already assigned", canAssign.Reason);
    }

    private async Task<int> CreateTicket()
    {
        await using var customer = host.CreateClient(Users.Customer);
        return await customer.CreateTicket("Queue permit");
    }
}
