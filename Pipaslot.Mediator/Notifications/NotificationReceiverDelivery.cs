using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;

namespace Pipaslot.Mediator.Notifications;

/// <summary>
/// Delivers a notification added outside of any mediator call straight to <see cref="NotificationReceiverMiddleware"/>.
/// Without that middleware registered nobody can ever see the notification, so the loss is logged as a warning instead
/// of being silent. The log carries only the type and source of the notification, never its content.
/// </summary>
internal static class NotificationReceiverDelivery
{
    public static void Send(IServiceProvider serviceProvider, Notification notification)
    {
        var receiver = serviceProvider.GetService<NotificationReceiverMiddleware>();
        if (receiver is not null)
        {
            receiver.SendNotifications(notification);
            return;
        }

        serviceProvider.GetService<ILogger<INotificationProvider>>()?.LogWarning(
            "A {NotificationType} notification from source '{Source}' was added outside of a mediator call and is lost, because no notification receiver is registered (UseNotificationReceiver).",
            notification.Type, notification.Source);
    }
}
