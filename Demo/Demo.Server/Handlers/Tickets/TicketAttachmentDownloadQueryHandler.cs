using Demo.Contracts;
using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Exceptions;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Handlers.Tickets;

public class TicketAttachmentDownloadQueryHandler(TicketStore store, CurrentUser user)
    : IRequestHandler<TicketAttachmentDownloadQuery, FileDownloadDto>, IHandlerAuthorization<TicketAttachmentDownloadQuery>
{
    public IPolicy Authorize(TicketAttachmentDownloadQuery action) => TicketPolicies.Access(store, user, action.TicketId);

    public Task<FileDownloadDto> Handle(TicketAttachmentDownloadQuery action, CancellationToken cancellationToken)
    {
        var file = store.FindAttachment(action.TicketId, action.AttachmentId)
                   ?? throw new ValidationException(["The attachment does not exist."]);
        return Task.FromResult(file);
    }
}
