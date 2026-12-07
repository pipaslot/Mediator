using Pipaslot.Mediator;

namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// Refused actions. The pages show the reason from the response, because error toasts exist only for calls over HTTP.
/// </summary>
public class ValidationAndAuthorizationTests : BaseTest
{
    [Test]
    public async Task CreateTicket_EmptyTitle_ShowsValidationErrors()
    {
        await new LoginPage(Page).SignIn(Users.Customer);
        var form = new NewTicketPage(Page);
        await form.Open();

        await form.Submit("");

        await Expect(Page.Error()).ToContainTextAsync("Title is required.");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.BaseUrl}/tickets/new");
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

        var response = await client.Mediator.Dispatch(new Demo.Contracts.Tickets.TicketCustomerNotifyCommand(1));

        // The detail of an unexpected exception stays in the server log
        response.Success.ShouldBeFalse();
        response.GetErrorMessage().ShouldBe("An unexpected error occurred while processing the request.");
    }
}
