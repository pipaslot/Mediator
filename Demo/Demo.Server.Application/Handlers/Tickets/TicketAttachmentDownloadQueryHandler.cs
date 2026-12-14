using Demo.Contracts;
using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using FluentValidation;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Http;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketAttachmentDownloadQueryHandler(TicketStore store, IClaimPrincipalAccessor user)
    : IRequestHandler<TicketAttachmentDownloadQuery, MediatorFileResult>, IHandlerAuthorization<TicketAttachmentDownloadQuery>
{
    public IPolicy Authorize(TicketAttachmentDownloadQuery action) => TicketPolicies.Access(store, user, action.TicketId);

    public Task<MediatorFileResult> Handle(TicketAttachmentDownloadQuery action, CancellationToken cancellationToken)
    {
        var file = store.FindAttachment(action.TicketId, action.AttachmentId)
                   ?? throw new ValidationException("The attachment does not exist.");
        return Task.FromResult(new MediatorFileResult(file.FileName, file.ContentType, file.Content));
    }
}
