using Demo.Contracts.Tickets;

namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// Cancellation reaches the handler: through the token of the circuit, or through the aborted HTTP request
/// </summary>
public class CancellationTests : BaseTest
{
    [Test]
    public async Task Search_NavigateAway_RequestCancelled()
    {
        var query = UniqueTitle();
        await new LoginPage(Page).SignIn(Users.Customer);
        await using var client = await MediatorClient.For(Page);
        var list = new TicketListPage(Page);
        await list.SearchQuery.FillAsync(query);
        await list.SearchButton.ClickAsync();
        // Nothing in the browser tells that the handler has started. It runs for 2 seconds.
        await Assert.That(async () => (await client.Mediator.ExecuteUnhandled(new TicketSearchStartedListQuery())).Contains(query))
            .Eventually(started => started.IsTrue(), TimeSpan.FromSeconds(2));

        await Page.NavigateByMenu("tickets/new");

        await Assert.That(async () => (await client.Mediator.ExecuteUnhandled(new TicketSearchCancelledListQuery())).Contains(query))
            .Eventually(cancelled => cancelled.IsTrue(), TimeSpan.FromSeconds(5));
    }
}
