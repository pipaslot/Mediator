using Pipaslot.Mediator.Middlewares;
using System;
using System.Collections.Generic;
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
    /// <para>
    /// When the rest of the pipeline throws, the notifications collected until then are raised before the exception
    /// continues, also by a nested call, whose notifications are then never added to the parent. A warning added before a
    /// failure reaches the user the same way in-process as over HTTP.
    /// </para>
    /// </remarks>
    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        try
        {
            await next(context).ConfigureAwait(false);
        }
        catch
        {
            Raise(context.Results.OfType<Notification>());
            throw;
        }

        Raise(context.Results.OfType<Notification>().Where(n => !context.IsNested || n.StopPropagation));
    }

    private void Raise(IEnumerable<Notification> collected)
    {
        var notifications = collected
            .OrderBy(m => m.Time)
            .ToArray();
        if (notifications.Length > 0)
        {
            NotificationReceived?.Invoke(this, new NotificationReceivedEventArgs(notifications));
        }
    }

    internal void SendNotifications(params Notification[] notifications)
    {
        NotificationReceived?.Invoke(this, new NotificationReceivedEventArgs(notifications));
    }
}