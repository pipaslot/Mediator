using Pipaslot.Mediator;
using Pipaslot.Mediator.Middlewares;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Application.MediatorMiddlewares;

/// <summary>
/// Shows a generic success notification after a command (<see cref="IMessage"/>) completes, unless its handler already
/// reported its own success (e.g. <c>Ticket #1 was created.</c>). Queries never get one.
/// <para>
/// Must run inside <c>UseNotificationReceiver()</c>, so that the receiver publishes the added notification. A failed
/// action throws through here and is translated later by the exception handlers, so this only sees completed calls.
/// </para>
/// </summary>
internal sealed class SuccessNotificationMiddleware : IMediatorMiddleware
{
    public const string DefaultMessage = "Changes were saved.";

    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        await next(context);

        // A nested command is a part of the outer one: one notification per user action
        if (context.IsNested
            || context.Action is not IMessage
            || context.Status != ExecutionStatus.Succeeded
            || context.Results.OfType<Notification>().Any(n => n.Type == NotificationType.Success))
        {
            return;
        }

        context.AddResult(new Notification
        {
            Content = DefaultMessage,
            Type = NotificationType.Success
        });
    }
}
