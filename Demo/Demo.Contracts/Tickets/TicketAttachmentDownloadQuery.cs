using Pipaslot.Mediator.Http;

namespace Demo.Contracts.Tickets;

/// <summary>
/// Authorized by its handler on the server, because the decision depends on the state of the ticket
/// </summary>
public record TicketAttachmentDownloadQuery(int TicketId, Guid AttachmentId) : IRequest<MediatorFileResult>, IHttpGetAllowed;
