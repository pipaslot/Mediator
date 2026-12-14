namespace Demo.Server.Application.Services.Tickets;

/// <summary>
/// Content of an attachment kept in <see cref="TicketStore"/>
/// </summary>
internal record TicketAttachmentFile(string FileName, string ContentType, byte[] Content);
