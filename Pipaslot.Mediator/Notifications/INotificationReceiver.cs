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
    /// A notification of a nested call is raised once, with the notifications of the root call, unless it has
    /// <see cref="Notification.StopPropagation"/>: such one is raised when the nested call finishes. Notifications added
    /// before an action throws are raised too, before the exception continues.
    /// </remarks>
    event EventHandler<NotificationReceivedEventArgs>? NotificationReceived;
}