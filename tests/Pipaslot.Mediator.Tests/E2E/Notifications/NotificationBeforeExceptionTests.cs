using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Notifications;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Tests.E2E.Notifications;

/// <summary>
/// A handler adds a warning and then throws, in-process, with <c>UseNotificationReceiver</c> registered. The receiver still
/// raises the warning, as the HTTP client does with the warning it finds in the failed response. A failed nested call never
/// adds its notifications to the parent, so a warning added there is not received, as it does not reach an HTTP response
/// either. Differs from <see cref="NestedCallNotificationTests"/>, where every call completes.
/// </summary>
public class NotificationBeforeExceptionTests
{
    [Fact]
    public async Task Dispatch_HandlerWarnsThenThrows_WarningReceived()
    {
        var (mediator, received) = CreateMediator();

        await mediator.Dispatch(new WarnThenFail());

        var notification = Assert.Single(received);
        Assert.Equal(WarnThenFailHandler.Warning, notification.Content);
    }

    [Fact]
    public async Task DispatchUnhandled_HandlerWarnsThenThrows_WarningReceived()
    {
        var (mediator, received) = CreateMediator();

        await Assert.ThrowsAnyAsync<Exception>(() => mediator.DispatchUnhandled(new WarnThenFail()));

        var notification = Assert.Single(received);
        Assert.Equal(WarnThenFailHandler.Warning, notification.Content);
    }

    [Fact]
    public async Task Dispatch_NestedHandlerWarnsThenThrows_WarningNotReceived()
    {
        var (mediator, received) = CreateMediator();

        await mediator.Dispatch(new Parent());

        Assert.Empty(received);
    }

    private static (IMediator Mediator, List<Notification> Received) CreateMediator()
    {
        var services = Factory.CreateServiceProvider(c => c
            .UseNotificationReceiver()
            .AddActions([typeof(Parent), typeof(WarnThenFail)])
            .AddHandlers([typeof(ParentHandler), typeof(WarnThenFailHandler)]));
        var scope = services.CreateScope().ServiceProvider;
        var received = new List<Notification>();
        scope.GetRequiredService<INotificationReceiver>().NotificationReceived += (_, args) => received.AddRange(args.Notifications);
        return (scope.GetRequiredService<IMediator>(), received);
    }

    private record Parent : IMessage;

    private record WarnThenFail : IMessage;

    private class ParentHandler(IMediator mediator) : IMessageHandler<Parent>
    {
        public Task Handle(Parent action, CancellationToken cancellationToken)
        {
            return mediator.DispatchUnhandled(new WarnThenFail(), cancellationToken);
        }
    }

    private class WarnThenFailHandler(INotificationProvider notifications) : IMessageHandler<WarnThenFail>
    {
        public const string Warning = "Escalation requested";

        public Task Handle(WarnThenFail action, CancellationToken cancellationToken)
        {
            notifications.AddWarning(Warning);
            throw new InvalidOperationException("External helpdesk is down");
        }
    }
}
