using Pipaslot.Mediator.Http;

namespace Demo.Contracts.Tickets;

/// <summary>CSV with the same tickets as returned by <see cref="TicketListQuery"/></summary>
[AuthenticatedPolicy]
public record TicketExportQuery : IRequest<MediatorFileResult>, IHttpGetAllowed;
