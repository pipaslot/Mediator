using Demo.Contracts;
using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using FluentValidation;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketAttachmentDownloadQueryHandler(TicketStore store, IClaimPrincipalAccessor user)
    : IRequestHandler<TicketAttachmentDownloadQuery, FileDownloadDto>, IHandlerAuthorization<TicketAttachmentDownloadQuery>
{
    public IPolicy Authorize(TicketAttachmentDownloadQuery action) => TicketPolicies.Access(store, user, action.TicketId);

    public Task<FileDownloadDto> Handle(TicketAttachmentDownloadQuery action, CancellationToken cancellationToken)
    {
        var file = store.FindAttachment(action.TicketId, action.AttachmentId)
                   ?? throw new ValidationException("The attachment does not exist.");
        return Task.FromResult(file);
    }
}
