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
    /// Only the root call raises: a notification of a nested call (<see cref="MediatorContext.IsNested"/>) reaches the
    /// receiver through the results of the root call, so it is received once. A notification with
    /// <see cref="Notification.StopPropagation"/> stays in the nested call and is never received, the same as over HTTP,
    /// where it does not reach the response.
    /// <para>
    /// When the rest of the pipeline throws, the notifications the root call collected until then are raised before the
    /// exception continues, so a warning added before a failure reaches the user in-process the same as over HTTP.
    /// </para>
    /// </remarks>
    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        if (context.IsNested)
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        try
        {
            await next(context).ConfigureAwait(false);
        }
        finally
        {
            Raise(context);
        }
    }

    private void Raise(MediatorContext context)
    {
        var notifications = context.Results
            .OfType<Notification>()
            .OrderBy(m => m.Time)
            .ToArray();
        if (notifications.Length > 0)
        {
            NotificationReceived?.Invoke(this, new NotificationReceivedEventArgs(notifications));
        }
    }

    /// <returns>False when nobody subscribed to <see cref="NotificationReceived"/>, so the notifications were not delivered</returns>
    internal bool SendNotifications(params Notification[] notifications)
    {
        var handler = NotificationReceived;
        if (handler is null)
        {
            return false;
        }

        handler.Invoke(this, new NotificationReceivedEventArgs(notifications));
        return true;
    }
}