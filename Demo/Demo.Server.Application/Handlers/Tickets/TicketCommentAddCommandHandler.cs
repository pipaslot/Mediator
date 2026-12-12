using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using FluentValidation;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketCommentAddCommandHandler(TicketStore store, IClaimPrincipalAccessor user)
    : IMessageHandler<TicketCommentAddCommand>, IHandlerAuthorization<TicketCommentAddCommand>
{
    public IPolicy Authorize(TicketCommentAddCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket => new RuleSet(
        Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "Closed tickets can not be commented.")));

    public async Task Handle(TicketCommentAddCommand action, CancellationToken cancellationToken)
    {
        var uploads = action.Attachments ?? [];
        if (uploads.Length > TicketCommentAddCommand.MaxAttachments)
        {
            throw new ValidationException($"A comment can have at most {TicketCommentAddCommand.MaxAttachments} attachments.");
        }

        var attachments = await TicketAttachmentReader.Read(uploads, cancellationToken);
        store.AddComment(action.TicketId, user.UserName(), action.Data.Text.Trim(), attachments);
    }
}
