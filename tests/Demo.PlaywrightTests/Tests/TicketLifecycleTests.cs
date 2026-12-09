namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// One ticket handled by two users: upload, assignment, success notifications (generic and raised by a nested call) and authorization
/// depending on the state of the ticket
/// </summary>
public class TicketLifecycleTests : BaseTest
{
    [Test]
    public async Task TicketLifecycle_CustomerCreatesAgentCloses_CustomerSeesClosedTicketWithDisabledComment()
    {
        var title = UniqueTitle();
        var attachment = new FilePayload { Name = "log.txt", MimeType = "text/plain", Buffer = "printer offline"u8.ToArray() };
        await new LoginPage(Page).SignIn(Users.Customer);
        var customerList = await new NewTicketPage(Page).Create(title, attachment);
        var agentPage = await NewBrowserPage();
        await new LoginPage(agentPage).SignIn(Users.Agent);

        await agentPage.NavigateByMenu("queue");
        var queue = new TicketListPage(agentPage);
        await queue.Row(title).GetByTestId("assign").ClickAsync();
        await Expect(queue.Row(title).GetByTestId("ticket-assignee")).ToHaveTextAsync(Users.Agent);
        // A command without its own success notification gets the generic one
        await Expect(agentPage.Toast("Changes were saved.")).ToHaveCountAsync(1);
        var agentDetail = await queue.Open(title);
        await agentDetail.AddComment("Restart the printer, please.");
        await agentDetail.CloseButton.ClickAsync();

        // The notification comes from a nested call of the close command and has to be shown exactly once
        await Expect(agentPage.Toast($"was closed, {Users.Customer} has been notified")).ToHaveCountAsync(1);
        await Expect(agentDetail.Status).ToHaveTextAsync("Closed");

        var customerDetail = await ReloadAndOpen(customerList, title);
        await Expect(customerDetail.Status).ToHaveTextAsync("Closed");
        await Expect(customerDetail.Comments).ToHaveTextAsync("Restart the printer, please.");
        await Expect(customerDetail.Attachment("log.txt")).ToBeVisibleAsync();
        await Expect(customerDetail.CommentText).ToBeDisabledAsync();
        await Expect(customerDetail.AddCommentButton).ToBeDisabledAsync();
        await Expect(customerDetail.AddCommentReason).ToContainTextAsync("Closed tickets can not be commented.");
    }

    private async Task<TicketDetailPage> ReloadAndOpen(TicketListPage list, string title)
    {
        await Page.GotoInteractive("");
        await Expect(list.Row(title).GetByTestId("ticket-status")).ToHaveTextAsync("Closed");
        return await list.Open(title);
    }
}
