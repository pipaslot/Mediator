using Demo.Contracts.Tickets;
using Demo.Server.Application.MediatorMiddlewares;
using Demo.Server.Tests.TestInfrastructure;
using Pipaslot.Mediator;

namespace Demo.Server.Tests.Application.MediatorMiddlewares;

/// <summary>
/// A command implementing <see cref="ITicketCommand"/> passes through <see cref="AuditMiddleware"/>, registered only for this
/// marker, which records the user and the command into the history of the ticket. A command rejected by its policy is not
/// recorded.
/// </summary>
public class AuditMiddlewareTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Dispatch_TicketCommand_RecordedInHistory()
    {
        await using var client = host.CreateClient(Users.Customer);
        var ticketId = await client.CreateTicket();

        await client.Mediator.DispatchUnhandled(new TicketCommentAddCommand(ticketId, new TicketCommentAddDto { Text = "Any news?" }));

        var detail = await client.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));
        var entry = Assert.Single(detail.History);
        Assert.Equal((Users.Customer, nameof(TicketCommentAddCommand)), (entry.User, entry.Action));
    }

    [Fact]
    public async Task Dispatch_TicketCommandRejectedByPolicy_NotRecordedInHistory()
    {
        await using var customer = host.CreateClient(Users.Customer);
        var ticketId = await customer.CreateTicket();
        await using var otherCustomer = host.CreateClient(Users.OtherCustomer);

        await otherCustomer.Mediator.Dispatch(new TicketCommentAddCommand(ticketId, new TicketCommentAddDto { Text = "Not mine" }));

        var detail = await customer.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));
        Assert.Empty(detail.History);
    }
}
