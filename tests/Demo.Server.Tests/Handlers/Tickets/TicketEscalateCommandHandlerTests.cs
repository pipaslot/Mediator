using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Tickets;
using Demo.Server.Tests.TestInfrastructure;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Tests.Handlers.Tickets;

/// <summary>
/// An agent escalates a ticket over HTTP. The handler adds a warning and calls the vendor through the internal nested
/// <see cref="TicketExternalSyncCommand"/>, which fails for a title containing <see cref="VendorHelpdeskClient.FailingTitle"/>.
/// The response then carries the warning and the generic error, never the text of the vendor's exception. The same scenario
/// through the UI in every render mode is covered by the Playwright tests.
/// </summary>
public class TicketEscalateCommandHandlerTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Dispatch_VendorFails_ReturnsErrorWithoutInternalDetail()
    {
        var ticketId = await CreateTicket($"Printer {VendorHelpdeskClient.FailingTitle}");
        await using var agent = host.CreateClient(Users.Agent);

        var response = await agent.Mediator.Dispatch(new TicketEscalateCommand(ticketId));

        Assert.True(response.Failure);
        Assert.DoesNotContain("vendor.internal", response.GetErrorMessage());
    }

    [Fact]
    public async Task Dispatch_VendorFails_ReturnsWarningAddedBeforeFailure()
    {
        var ticketId = await CreateTicket($"Printer {VendorHelpdeskClient.FailingTitle}");
        await using var agent = host.CreateClient(Users.Agent);

        var response = await agent.Mediator.Dispatch(new TicketEscalateCommand(ticketId));

        Assert.Contains(response.Results.OfType<Notification>(), n => n.Type == NotificationType.Warning);
    }

    [Fact]
    public async Task Dispatch_VendorSucceeds_TimelineHasReference()
    {
        var ticketId = await CreateTicket("Printer");
        await using var agent = host.CreateClient(Users.Agent);

        await agent.Mediator.DispatchUnhandled(new TicketEscalateCommand(ticketId));

        var detail = await agent.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));
        var escalated = Assert.Single(detail.Timeline.OfType<TicketEscalatedDto>());
        Assert.StartsWith("VENDOR-", escalated.ExternalReference);
    }

    [Fact]
    public async Task Execute_ExternalSyncCalledDirectly_Rejected()
    {
        var ticketId = await CreateTicket("Printer");
        await using var agent = host.CreateClient(Users.Agent);

        var response = await agent.Mediator.Execute(new TicketExternalSyncCommand(ticketId));

        Assert.True(response.Failure);
    }

    private async Task<int> CreateTicket(string titlePrefix)
    {
        await using var customer = host.CreateClient(Users.Customer);
        return await customer.CreateTicket(titlePrefix);
    }
}
