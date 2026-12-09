using System;

namespace Pipaslot.Mediator.Notifications;

/// <summary>
/// Receives a notifications from mediator communication
/// </summary>
public interface INotificationReceiver
{
    /// <summary>
    /// Raised with the notifications collected by an action once its pipeline finishes, ordered by
    /// <see cref="Notification.Time"/>, but only when the pipeline contains
    /// <see cref="Pipaslot.Mediator.MiddlewareRegistratorExtensions.UseNotificationReceiver(Pipaslot.Mediator.Configuration.IMiddlewareRegistrator)"/>. Raised immediately for a
    /// notification added outside of any action execution, or when <see cref="INotificationProvider"/> was registered with
    /// <c>addContextAccessor: false</c>. Not raised for an action that produced no notification.
    /// </summary>
    /// <remarks>
    /// Raised by the root call only. A notification of a nested call is raised once, with the notifications of the root
    /// call, and one with <see cref="Notification.StopPropagation"/> is not raised at all, the same as over HTTP.
    /// Notifications added before an action throws are raised too, before the exception continues.
    /// </remarks>
    event EventHandler<NotificationReceivedEventArgs>? NotificationReceived;
}