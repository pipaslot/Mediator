namespace Demo.PlaywrightTests.Pages;

internal class NewTicketPage(IPage page)
{
    public async Task Open()
    {
        await page.NavigateByMenu("tickets/new");
        await Assertions.Expect(page.GetByTestId("title")).ToBeVisibleAsync();
    }

    public async Task Submit(string title, FilePayload? attachment = null)
    {
        await page.GetByTestId("title").FillAsync(title);
        await page.GetByTestId("description").FillAsync("Created by an automated test");
        if (attachment is not null)
        {
            await page.GetByTestId("attachment").SetInputFilesAsync(attachment);
        }

        await page.GetByTestId("create").ClickAsync();
    }

    /// <summary>Creates a ticket and ends on the list containing it</summary>
    public async Task<TicketListPage> Create(string title, FilePayload? attachment = null)
    {
        await Open();
        await Submit(title, attachment);

        var list = new TicketListPage(page);
        await Assertions.Expect(list.Row(title)).ToBeVisibleAsync();
        return list;
    }
}
