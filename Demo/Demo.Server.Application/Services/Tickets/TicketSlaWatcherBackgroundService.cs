using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Demo.Server.Application.Services.Tickets;

/// <summary>
/// Escalates a ticket nobody took within <see cref="Sla"/>. Runs in the background without a user, so it calls
/// <see cref="TicketEscalationService"/> directly instead of dispatching an action: there is no user to authorize.
/// </summary>
/// <remarks>
/// A hosted service is a singleton and lives as long as the application. It therefore holds no services itself and creates
/// a scope for every run, as a scoped service (a DbContext in a real application) must not outlive one unit of work.
/// </remarks>
internal class TicketSlaWatcherBackgroundService(IServiceScopeFactory scopeFactory, ILogger<TicketSlaWatcherBackgroundService> logger) : BackgroundService
{
    /// <summary>How long a ticket may stay new before it is escalated</summary>
    public static readonly TimeSpan Sla = TimeSpan.FromMinutes(30);

    /// <summary>Recorded as the author of an escalation made by the watcher</summary>
    public const string Author = "system";

    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await EscalateOverdue(DateTime.UtcNow, stoppingToken);
        }
    }

    /// <summary>
    /// Escalates every new ticket older than <see cref="Sla"/> at <paramref name="now"/>. A failure of one ticket is
    /// logged and does not stop the others, the ticket is tried again on the next run.
    /// </summary>
    public async Task EscalateOverdue(DateTime now, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<TicketStore>();
        var escalation = scope.ServiceProvider.GetRequiredService<TicketEscalationService>();
        foreach (var ticketId in store.ListUnescalatedNewCreatedBefore(now - Sla))
        {
            try
            {
                await escalation.Escalate(ticketId, Author, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "Ticket #{TicketId} could not be escalated.", ticketId);
            }
        }
    }
}
