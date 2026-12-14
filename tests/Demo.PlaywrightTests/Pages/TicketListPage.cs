namespace Demo.PlaywrightTests.Pages;

/// <summary>The list of own tickets and the queue of the agents, which share the table</summary>
internal class TicketListPage(IPage page)
{
    public ILocator Row(string title) => page.GetByTestId("ticket-row").Filter(new() { HasText = title });

    public ILocator SearchQuery => page.GetByTestId("search-query");

    public ILocator SearchButton => page.GetByTestId("search");

    public ILocator Searching => page.GetByTestId("searching");

    public async Task<TicketDetailPage> Open(string title)
    {
        await Row(title).GetByRole(AriaRole.Link, new() { Name = title }).ClickAsync();
        var detail = new TicketDetailPage(page);
        await Assertions.Expect(detail.Title).ToHaveTextAsync(title);
        return detail;
    }
}
