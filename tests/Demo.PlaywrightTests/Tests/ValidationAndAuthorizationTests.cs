using Demo.Contracts.Tickets;
using Pipaslot.Mediator;

namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// Refused actions. Forms validate in the browser before sending, by the validators the server uses again for every call.
/// Other refusals are shown from the response, because error toasts exist only for calls over HTTP.
/// </summary>
public class ValidationAndAuthorizationTests : BaseTest
{
    [Test]
    public async Task CreateTicket_EmptyTitle_ShowsValidationMessageWithoutSending()
    {
        await new LoginPage(Page).SignIn(Users.Customer);
        var form = new NewTicketPage(Page);
        await form.Open();

        await form.Submit("");

        await Expect(Page.ValidationMessage()).ToHaveTextAsync("'Title' must not be empty.");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.BaseUrl}/tickets/new");
    }

    [Test]
    public async Task AddComment_Empty_ShowsValidationMessageWithDisplayName()
    {
        var title = UniqueTitle();
        await new LoginPage(Page).SignIn(Users.Customer);
        var detail = await (await new NewTicketPage(Page).Create(title)).Open(title);

        await detail.AddCommentButton.ClickAsync();

        // The property is named Text, its DisplayAttribute names it Comment
        await Expect(Page.ValidationMessage()).ToHaveTextAsync("'Comment' must not be empty.");
    }

    [Test]
    public async Task CreateTicket_DirectHttpCallWithEmptyTitle_RejectedByServer()
    {
        await new LoginPage(Page).SignIn(Users.Customer);
        await using var client = await MediatorClient.For(Page);

        var response = await client.Mediator.Dispatch(new TicketCreateCommand(new TicketCreateDto { Title = "" }));

        response.Success.ShouldBeFalse();
        response.GetErrorMessage().ShouldBe("'Title' must not be empty.");
    }

    [Test]
    public async Task CreateTicket_AttachmentOverLimit_RejectedAndNotStored()
    {
        var title = UniqueTitle();
        await new LoginPage(Page).SignIn(Users.Customer);
        await using var client = await MediatorClient.For(Page);
        var content = new MemoryStream(new byte[TicketAttachmentUploadDto.MaxSize + 1024 * 1024]);

        var response = await client.Mediator.Dispatch(new TicketCreateCommand(
            new TicketCreateDto { Title = title },
            new TicketAttachmentUploadDto("big.bin", "application/octet-stream", content)));

        response.Success.ShouldBeFalse();
        var tickets = await client.Mediator.ExecuteUnhandled(new TicketListQuery());
        tickets.ShouldNotContain(t => t.Title == title);
    }

    [Test]
    public async Task AssignTicket_AlreadyAssigned_RejectedWithReason()
    {
        await new LoginPage(Page).SignIn(Users.Customer);
        var title = UniqueTitle();
        await new NewTicketPage(Page).Create(title);
        var agentPage = await NewBrowserPage();
        await new LoginPage(agentPage).SignIn(Users.Agent);
        await using var agent = await MediatorClient.For(agentPage);
        var ticket = (await agent.Mediator.ExecuteUnhandled(new TicketListQuery())).Single(t => t.Title == title);
        await agent.Mediator.DispatchUnhandled(new TicketAssignCommand(ticket.Id));

        var response = await agent.Mediator.Dispatch(new TicketAssignCommand(ticket.Id));

        response.Success.ShouldBeFalse();
        response.GetErrorMessage().ShouldContain($"The ticket is already assigned to {Users.Agent}.");
    }

    [Test]
    public async Task AgentQueue_Customer_LinkHiddenAndDirectUrlShowsForbiddenMessage()
    {
        await new LoginPage(Page).SignIn(Users.Customer);

        await Page.GotoInteractive("queue");

        await Expect(Page.Error()).ToContainTextAsync("Role 'Agent' is required.");
        await Expect(Page.GetByTestId("ticket-table")).ToHaveCountAsync(0);
        await Expect(Page.Locator("a.nav-link[href='queue']")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task InternalAction_DirectHttpCall_RejectedWithGenericMessage()
    {
        await new LoginPage(Page).SignIn(Users.Customer);
        await using var client = await MediatorClient.For(Page);

        var response = await client.Mediator.Dispatch(new TicketCustomerNotifyCommand(1));

        // The detail of an unexpected exception stays in the server log
        response.Success.ShouldBeFalse();
        response.GetErrorMessage().ShouldBe("An unexpected error occurred while processing the request.");
    }
}
