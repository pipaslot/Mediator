using System.Collections.Concurrent;

namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// An agent escalates a ticket, the handler warns the user and then calls the vendor's helpdesk through a nested internal
/// action. For a ticket with "outage" in its title the vendor fails with an exception: the user sees the warning next to a
/// generic error, and the internal text of the exception never reaches the browser, neither in the page nor in a response.
/// </summary>
public class EscalationTests : BaseTest
{
    /// <summary>Part of the message of the exception thrown by the fake vendor client</summary>
    private const string InternalDetail = "helpdesk.vendor.internal";

    [Test]
    public async Task Escalate_VendorSucceeds_TimelineShowsReference()
    {
        var detail = await OpenTicketAsAgent(UniqueTitle());

        await detail.EscalateButton.ClickAsync();

        await Expect(detail.Escalated).ToContainTextAsync("VENDOR-");
        await Expect(Page.Toast("was escalated as VENDOR-")).ToHaveCountAsync(1);
    }

    [Test]
    public async Task Escalate_VendorFails_WarningAndGenericErrorShown()
    {
        var detail = await OpenTicketAsAgent($"{UniqueTitle()} outage");

        await detail.EscalateButton.ClickAsync();

        await Expect(Page.Error()).ToHaveTextAsync("The ticket could not be escalated. Try it again later.");
        // Added by the handler before the failing call, it must survive the exception in every render mode
        await Expect(Page.Toast("was requested")).ToHaveCountAsync(1);
        await Expect(detail.Escalated).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Escalate_VendorFails_InternalDetailNotInPageOrResponses()
    {
        var detail = await OpenTicketAsAgent($"{UniqueTitle()} outage");
        var responses = WatchResponseBodies();

        await detail.EscalateButton.ClickAsync();

        await Expect(Page.Error()).ToBeVisibleAsync();
        (await Page.ContentAsync()).ShouldNotContain(InternalDetail);
        responses.ShouldAllBe(body => !body.Contains(InternalDetail));
    }

    /// <summary>Creates a ticket of the customer in <see cref="PageTest.Page"/>, then signs in the agent there and opens it</summary>
    private async Task<TicketDetailPage> OpenTicketAsAgent(string title)
    {
        await new LoginPage(Page).SignIn(Users.Customer);
        await new NewTicketPage(Page).Create(title);
        await new LoginPage(Page).SignIn(Users.Agent);
        await Page.NavigateByMenu("queue");
        return await new TicketListPage(Page).Open(title);
    }

    private ConcurrentQueue<string> WatchResponseBodies()
    {
        var bodies = new ConcurrentQueue<string>();
        Page.Response += async (_, response) =>
        {
            try
            {
                bodies.Enqueue(await response.TextAsync());
            }
            catch (PlaywrightException)
            {
                // A redirect or an aborted response has no body
            }
        };
        return bodies;
    }
}
