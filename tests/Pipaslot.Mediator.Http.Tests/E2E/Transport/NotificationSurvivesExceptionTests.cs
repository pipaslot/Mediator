using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using Pipaslot.Mediator.Notifications;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// A server handler adds a warning notification and then throws. The client receives a failure, and the warning raised
/// before the exception still reaches it next to the error. Differs from <see cref="UnhandledServerFailureTests"/>,
/// where the handler only throws.
/// </summary>
public class NotificationSurvivesExceptionTests
{
    private const string Warning = "Escalation requested";

    [Fact]
    public async Task Execute_HandlerWarnsThenThrows_ClientReceivesWarningAndFailure()
    {
        await using var host = await MediatorTestHost.Start(
            server: s => s.AddActions([typeof(WarnThenFail)]).AddHandlers([typeof(WarnThenFailHandler)]),
            client: c => c.AddActions([typeof(WarnThenFail)]));

        var response = await host.Client.Execute(new WarnThenFail());

        Assert.True(response.Failure);
        Assert.Contains(response.Results.OfType<Notification>(), n => n.Type == NotificationType.Warning && n.Content == Warning);
    }

    private record WarnThenFail : IRequest<string>;

    private class WarnThenFailHandler(INotificationProvider notifications) : IRequestHandler<WarnThenFail, string>
    {
        public Task<string> Handle(WarnThenFail action, CancellationToken cancellationToken)
        {
            notifications.AddWarning(Warning);
            throw new InvalidOperationException("External helpdesk is down");
        }
    }
}
