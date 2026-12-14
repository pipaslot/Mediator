using Demo.Contracts.Tickets;
using Demo.Server.Tests.TestInfrastructure;
using Pipaslot.Mediator;

namespace Demo.Server.Tests.Application.Handlers.Tickets;

/// <summary>
/// A comment carries several attachments, uploaded as several streams in one multipart request. Each of them is stored
/// with the size that was uploaded. The single attachment of a new ticket is covered by <see cref="TicketDetailQueryHandlerTests"/>.
/// </summary>
public class TicketCommentAddCommandHandlerTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Dispatch_CommentWithTwoAttachments_StoresBothWithUploadedSizes()
    {
        await using var client = host.CreateClient(Users.Customer);
        var ticketId = await client.CreateTicket();

        await client.Mediator.DispatchUnhandled(new TicketCommentAddCommand(ticketId, new TicketCommentAddDto { Text = "Logs attached" },
        [
            new TicketAttachmentUploadDto("first.bin", "application/octet-stream", new MemoryStream(new byte[70_000])),
            new TicketAttachmentUploadDto("second.txt", "text/plain", new MemoryStream([1, 2]))
        ]));

        var detail = await client.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));
        Assert.Equal([("first.bin", 70_000L), ("second.txt", 2L)], detail.Attachments.Select(a => (a.FileName, a.Size)));
    }
}
