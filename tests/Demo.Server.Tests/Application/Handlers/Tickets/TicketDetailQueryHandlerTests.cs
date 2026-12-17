using Demo.Contracts.Tickets;
using Demo.Server.Tests.TestInfrastructure;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Demo.Server.Tests.Application.Handlers.Tickets;

/// <summary>
/// The detail of a ticket travels through the whole transport configured as in the Demo: the attachment is uploaded as
/// multipart, and the timeline is a collection of an interface type, whose items keep their concrete types only when the
/// serializer and the trusted result types of the client agree with the server.
/// </summary>
public class TicketDetailQueryHandlerTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Execute_CustomerOwnTicket_CanAssignIsDeniedWithReason()
    {
        await using var client = host.CreateClient(Users.Customer);
        var ticketId = await client.CreateTicket();

        var detail = await client.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));

        var canAssign = client.Services.GetRequiredService<IRuleSetEvaluator>().Evaluate(detail.CanAssign);
        Assert.Equal(AccessType.Deny, canAssign.Access);
        Assert.Contains("Only agents and admins can assign tickets.", canAssign.Reason);
    }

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
    public async Task Execute_DetailOfTicketWithAttachment_AttachmentHasUploadedSize()
    {
        await using var client = host.CreateClient(Users.Customer);
        var ticketId = await client.CreateTicket(attachment: new TicketAttachmentUploadDto("log.txt", "text/plain", new MemoryStream([1, 2, 3])));

        var detail = await client.Mediator.ExecuteUnhandled(new TicketDetailQuery(ticketId));

        var attachment = Assert.Single(detail.Attachments);
        Assert.Equal(3, attachment.Size);
    }
}
