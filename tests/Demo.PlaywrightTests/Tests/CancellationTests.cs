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
        var list = new TicketListPage(Page);
        await list.SearchQuery.FillAsync(query);
        await list.SearchButton.ClickAsync();
        await Expect(list.Searching).ToBeVisibleAsync();
        // Nothing in the browser tells that the handler has started. It runs for 2 seconds.
        await Task.Delay(500);

        await Page.NavigateByMenu("tickets/new");

        await using var client = await MediatorClient.For(Page);
        await Assert.That(async () => (await client.Mediator.ExecuteUnhandled(new TicketSearchCancelledListQuery())).Contains(query))
            .Eventually(contains => contains.IsTrue(), TimeSpan.FromSeconds(5));
    }
}
