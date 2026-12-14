using Demo.Contracts.Tickets;

namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// A customer guessing the address of data of another customer, through the UI or directly through the endpoint.
/// Unlike <see cref="ValidationAndAuthorizationTests"/>, which checks access by role, these check access by ownership.
/// </summary>
public class DataIsolationTests : BaseTest
{
    [Test]
    public async Task TicketDetail_OtherCustomer_ShowsForbiddenMessage()
    {
        var ticketUrl = await CreateTicketOfCustomer();
        var otherCustomer = await NewBrowserPage();
        await new LoginPage(otherCustomer).SignIn(Users.OtherCustomer);

        await otherCustomer.GotoInteractive(ticketUrl);

        await Expect(otherCustomer.Error()).ToContainTextAsync("The ticket belongs to another customer.");
        await Expect(new TicketDetailPage(otherCustomer).Title).ToHaveCountAsync(0);
    }

    [Test]
    public async Task AttachmentDownload_OtherCustomer_FileNotReturned()
    {
        var content = "secret of alice"u8.ToArray();
        await CreateTicketOfCustomer(new FilePayload { Name = "secret.txt", MimeType = "text/plain", Buffer = content });
        var downloadUrl = await new TicketDetailPage(Page).Attachment("secret.txt").GetAttributeAsync("href");
        var otherCustomer = await NewBrowserPage();
        await new LoginPage(otherCustomer).SignIn(Users.OtherCustomer);

        var response = await otherCustomer.APIRequest.GetAsync(downloadUrl!);

        var body = await response.BodyAsync();
        body.ShouldNotBe(content);
        System.Text.Encoding.UTF8.GetString(body).ShouldContain("The ticket belongs to another customer.");
    }

    [Test]
    public async Task Export_OtherCustomer_DoesNotContainTicket()
    {
        var title = UniqueTitle();
        await CreateTicketOfCustomer(title: title);
        var otherCustomer = await NewBrowserPage();
        await new LoginPage(otherCustomer).SignIn(Users.OtherCustomer);
        await otherCustomer.NavigateByMenu("export");

        var download = await otherCustomer.RunAndWaitForDownloadAsync(() => otherCustomer.GetByTestId("export-csv").ClickAsync());

        var csv = await File.ReadAllTextAsync(await download.PathAsync());
        csv.ShouldNotContain(title);
        csv.ShouldNotContain($",{Users.Customer},");
    }

    [Test]
    public async Task MediatorEndpoint_Anonymous_Rejected()
    {
        await using var anonymous = await MediatorClient.For(Page);

        var response = await anonymous.Mediator.Execute(new TicketListQuery());

        response.Success.ShouldBeFalse();
    }

    /// <summary>Signs <see cref="PageTest.Page"/> in as the customer and leaves it on the detail of a new ticket</summary>
    /// <returns>Relative address of the ticket</returns>
    private async Task<string> CreateTicketOfCustomer(FilePayload? attachment = null, string? title = null)
    {
        title ??= UniqueTitle();
        await new LoginPage(Page).SignIn(Users.Customer);
        var list = await new NewTicketPage(Page).Create(title, attachment);
        await list.Open(title);
        return new Uri(Page.Url).AbsolutePath.TrimStart('/');
    }
}
