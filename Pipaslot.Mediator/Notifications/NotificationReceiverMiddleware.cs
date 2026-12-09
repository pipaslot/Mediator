using Pipaslot.Mediator.Middlewares;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Notifications;

/// <summary>
/// Expose all notifications sent as action results via event handler <see cref="INotificationReceiver.NotificationReceived"/>. 
/// You can then inject the <see cref="INotificationReceiver"/> and process/show all notifications via your own notification component (push notifications).
/// </summary>
public class NotificationReceiverMiddleware : IMediatorMiddleware, INotificationReceiver
{
    /// <inheritdoc/>
    public event EventHandler<NotificationReceivedEventArgs>? NotificationReceived;

    /// <summary>
    /// Runs the rest of the pipeline, then raises <see cref="NotificationReceived"/> with all <see cref="Notification"/>s
    /// found in <see cref="MediatorContext.Results"/>, ordered by <see cref="Notification.Time"/>.
    /// </summary>
    /// <remarks>
    /// A nested call (<see cref="MediatorContext.IsNested"/>) raises only its notifications with
    /// <see cref="Notification.StopPropagation"/>. The others are added to the results of the parent call, which raises
    /// them, so every notification is received once.
    /// </remarks>
    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        await next(context).ConfigureAwait(false);

        var notifications = context.Results
            .OfType<Notification>()
            .Where(n => !context.IsNested || n.StopPropagation)
            .OrderBy(m => m.Time)
            .ToArray();
        if (notifications.Any())
        {
            NotificationReceived?.Invoke(this, new NotificationReceivedEventArgs(notifications));
        }
    }

    internal void SendNotifications(params Notification[] notifications)
    {
        NotificationReceived?.Invoke(this, new NotificationReceivedEventArgs(notifications));
    }
}