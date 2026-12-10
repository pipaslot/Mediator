using Demo.Server.Application.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Microsoft.Extensions.Logging;
using Pipaslot.Mediator.Http;
using System.Net;

namespace Demo.Server.Application.MediatorExceptionHandlers;

/// <summary>
/// Reports a concurrent change of a ticket to the client with its own message and the 409 status code.
/// Messages of other exceptions reach the client as a generic message only.
/// </summary>
internal class TicketConflictExceptionHandler : IMediatorExceptionHandler<TicketConflictException>
{
    public Task Handle(TicketConflictException exception, IMediatorExceptionContext context)
    {
        context.Context.SetResponseStatusCodeHint((int)HttpStatusCode.Conflict);
        context.SetHandled(exception.Message);
        context.SetLogLevel(LogLevel.Information);
        return Task.CompletedTask;
    }
}
