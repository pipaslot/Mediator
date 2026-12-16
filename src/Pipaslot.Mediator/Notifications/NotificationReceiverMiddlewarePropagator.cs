using System;

namespace Pipaslot.Mediator.Notifications;

internal class NotificationReceiverMiddlewarePropagator(IServiceProvider serviceProvider) : INotificationProvider
{
    public void Add(Notification notification)
    {
        NotificationReceiverDelivery.Send(serviceProvider, notification);
    }
}