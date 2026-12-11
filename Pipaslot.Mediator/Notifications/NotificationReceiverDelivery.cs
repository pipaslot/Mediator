using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;

namespace Pipaslot.Mediator.Notifications;

/// <summary>
/// Delivers a notification added outside of any mediator call straight to the subscribers of
/// <see cref="INotificationReceiver.NotificationReceived"/> in the same scope. Without a subscriber nobody can ever see the
/// notification, so the loss is logged as a warning instead of being silent. The log carries only the type and source of the notification, never its content.
/// </summary>
internal static class NotificationReceiverDelivery
{
    public static void Send(IServiceProvider serviceProvider, Notification notification)
    {
        var receiver = serviceProvider.GetService<NotificationReceiverMiddleware>();
        if (receiver is not null && receiver.SendNotifications(notification))
        {
            return;
        }

        serviceProvider.GetService<ILogger<INotificationProvider>>()?.LogWarning(
            "A {NotificationType} notification from source '{Source}' was added outside of a mediator call and is lost, because nothing in the same scope subscribes to INotificationReceiver.NotificationReceived.",
            notification.Type, notification.Source);
    }
}
