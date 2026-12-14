using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Tickets;
using Demo.Server.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pipaslot.Mediator;

namespace Demo.Server.Tests.Application.Services.Tickets;

/// <summary>
/// The background service escalates new tickets older than the SLA, without a user and without the mediator. A run is
/// started directly with a time after the SLA, instead of waiting for the timer. Escalation requested by a user is covered
/// by <see cref="Handlers.Tickets.TicketEscalateCommandHandlerTests"/>, both share <see cref="TicketEscalationService"/>.
/// </summary>
public class TicketSlaWatcherBackgroundServiceTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    private TicketSlaWatcherBackgroundService WatcherBackgroundService => host.ServerServices.GetServices<IHostedService>().OfType<TicketSlaWatcherBackgroundService>().Single();

    private static DateTime AfterSla => DateTime.UtcNow + TicketSlaWatcherBackgroundService.Sla + TimeSpan.FromMinutes(1);

    [Fact]
    public async Task EscalateOverdue_NewTicketAfterSla_EscalatedBySystem()
    {
        await using var customer = host.CreateClient(Users.Customer);
        var ticketId = await customer.CreateTicket();

        await WatcherBackgroundService.EscalateOverdue(AfterSla, CancellationToken.None);

        var escalated = Assert.Single(await GetEscalations(ticketId));
        Assert.Equal(TicketSlaWatcherBackgroundService.Author, escalated.Author);
    }

    [Fact]
    public async Task EscalateOverdue_NewTicketWithinSla_NotEscalated()
    {
        await using var customer = host.CreateClient(Users.Customer);
        var ticketId = await customer.CreateTicket();

        await WatcherBackgroundService.EscalateOverdue(DateTime.UtcNow, CancellationToken.None);

        Assert.Empty(await GetEscalations(ticketId));
    }

    [Fact]
    public async Task EscalateOverdue_AssignedTicket_NotEscalated()
    {
        await using var customer = host.CreateClient(Users.Customer);
        var ticketId = await customer.CreateTicket();
        await using var agent = host.CreateClient(Users.Agent);
        await agent.Mediator.DispatchUnhandled(new TicketAssignCommand(ticketId));

        await WatcherBackgroundService.EscalateOverdue(AfterSla, CancellationToken.None);

        Assert.Empty(await GetEscalations(ticketId));
    }

    [Fact]
    public async Task EscalateOverdue_VendorFailsForOneTicket_OthersEscalated()
    {
        await using var customer = host.CreateClient(Users.Customer);
        var failingId = await customer.CreateTicket($"Printer {VendorHelpdeskClient.FailingTitle}");
        var ticketId = await customer.CreateTicket();

        await WatcherBackgroundService.EscalateOverdue(AfterSla, CancellationToken.None);

        Assert.Empty(await GetEscalations(failingId));
        Assert.Single(await GetEscalations(ticketId));
    }

    [Fact]
    public async Task EscalateOverdue_SecondRun_EscalatesOnce()
    {
        await using var customer = host.CreateClient(Users.Customer);
        var ticketId = await customer.CreateTicket();

        await WatcherBackgroundService.EscalateOverdue(AfterSla, CancellationToken.None);
        await WatcherBackgroundService.EscalateOverdue(AfterSla, CancellationToken.None);

        Assert.Single(await GetEscalations(ticketId));
    }

    private async Task<TicketEscalatedDto[]> GetEscalations(int ticketId)
    {
        await using var agent = host.CreateClient(Users.Agent);
        var detail = await agent.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));
        return detail.Timeline.OfType<TicketEscalatedDto>().ToArray();
    }
}
