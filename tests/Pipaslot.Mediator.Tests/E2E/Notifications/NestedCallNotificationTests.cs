using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Notifications;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Tests.E2E.Notifications;

/// <summary>
/// A handler adds a notification inside a nested call, and <c>UseNotificationReceiver</c> runs for both the root and the
/// nested call. The nested call passes the notification to the results of its parent, so the receiver raises it once, from
/// the root call. A notification with <see cref="Notification.StopPropagation"/> never reaches the parent and is raised
/// from the nested call. The unit tests of <see cref="NotificationReceiverMiddleware"/> cover a single call.
/// </summary>
public class NestedCallNotificationTests
{
    [Fact]
    public async Task Dispatch_NestedCallAddsNotification_ReceivedOnce()
    {
        var (mediator, received) = CreateMediator();

        await mediator.DispatchUnhandled(new ParentMessage(StopPropagation: false));

        var notification = Assert.Single(received);
        Assert.Equal(ChildMessageHandler.Content, notification.Content);
    }

    [Fact]
    public async Task Dispatch_NestedCallAddsNotificationWithStopPropagation_ReceivedOnce()
    {
        var (mediator, received) = CreateMediator();

        await mediator.DispatchUnhandled(new ParentMessage(StopPropagation: true));

        var notification = Assert.Single(received);
        Assert.Equal(ChildMessageHandler.Content, notification.Content);
    }

    private static (IMediator Mediator, List<Notification> Received) CreateMediator()
    {
        var services = Factory.CreateServiceProvider(c => c
            .UseNotificationReceiver()
            .AddActions([typeof(ParentMessage), typeof(ChildMessage)])
            .AddHandlers([typeof(ParentMessageHandler), typeof(ChildMessageHandler)]));
        var scope = services.CreateScope().ServiceProvider;
        var received = new List<Notification>();
        scope.GetRequiredService<INotificationReceiver>().NotificationReceived += (_, args) => received.AddRange(args.Notifications);
        return (scope.GetRequiredService<IMediator>(), received);
    }

    private record ParentMessage(bool StopPropagation) : IMessage;

    private record ChildMessage(bool StopPropagation) : IMessage;

    private class ParentMessageHandler(IMediator mediator) : IMessageHandler<ParentMessage>
    {
        public Task Handle(ParentMessage action, CancellationToken cancellationToken)
        {
            return mediator.DispatchUnhandled(new ChildMessage(action.StopPropagation), cancellationToken);
        }
    }

    private class ChildMessageHandler(INotificationProvider notifications) : IMessageHandler<ChildMessage>
    {
        public const string Content = "Saved by the nested call";

        public Task Handle(ChildMessage action, CancellationToken cancellationToken)
        {
            notifications.AddSuccess(Content, stopPropagation: action.StopPropagation);
            return Task.CompletedTask;
        }
    }
}
