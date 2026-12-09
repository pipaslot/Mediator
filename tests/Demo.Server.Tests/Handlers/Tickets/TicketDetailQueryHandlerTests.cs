using Demo.Contracts.Tickets;
using Demo.Server.Tests.TestInfrastructure;
using Pipaslot.Mediator;

namespace Demo.Server.Tests.Handlers.Tickets;

/// <summary>
/// The detail of a ticket travels through the whole transport configured as in the Demo: the attachments are uploaded as
/// multipart (several streams in one request for a comment), and the timeline is a collection of an interface type, whose
/// items keep their concrete types only when the serializer and the trusted result types of the client agree with the server.
/// </summary>
public class TicketDetailQueryHandlerTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Execute_DetailOfTicketWithAttachmentAndComment_TimelineKeepsConcreteItemTypes()
    {
        await using var client = host.CreateClient(Users.Customer);
        var ticketId = await client.CreateTicket(attachment: new TicketAttachmentUploadDto("log.txt", "text/plain", new MemoryStream([1, 2, 3])));
        await client.Mediator.DispatchUnhandled(new TicketCommentAddCommand(ticketId, new TicketCommentAddDto { Text = "Still broken" }));

        var detail = await client.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));

        Assert.Collection(detail.Timeline,
            item => Assert.Equal(TicketStatus.New, Assert.IsType<TicketStatusChangedDto>(item).Status),
            item => Assert.Equal("log.txt", Assert.IsType<TicketAttachmentAddedDto>(item).FileName),
            item => Assert.Equal("Still broken", Assert.IsType<TicketCommentAddedDto>(item).Text));
    }

    [Fact]
    public async Task Execute_DetailOfTicketWithCommentOfTwoAttachments_AttachmentsHaveUploadedSizes()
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

    [Fact]
    public async Task Execute_DetailOfTicketWithAttachment_AttachmentHasUploadedSize()
    {
        await using var client = host.CreateClient(Users.Customer);
        var ticketId = await client.CreateTicket(attachment: new TicketAttachmentUploadDto("log.txt", "text/plain", new MemoryStream([1, 2, 3])));

        var detail = await client.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));

        var attachment = Assert.Single(detail.Attachments);
        Assert.Equal(3, attachment.Size);
    }
}
