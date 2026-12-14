namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// Plain links calling requests allowed over HTTP GET, which respond with a file instead of JSON
/// </summary>
public class DownloadTests : BaseTest
{
    [Test]
    public async Task Attachment_Download_ReturnsUploadedFile()
    {
        var title = UniqueTitle();
        var content = Enumerable.Range(0, 100_000).Select(i => (byte)i).ToArray();
        await new LoginPage(Page).SignIn(Users.Customer);
        var list = await new NewTicketPage(Page).Create(title, new FilePayload { Name = "dump.bin", MimeType = "application/octet-stream", Buffer = content });
        var detail = await list.Open(title);

        var download = await Page.RunAndWaitForDownloadAsync(() => detail.Attachment("dump.bin").ClickAsync());

        download.SuggestedFilename.ShouldBe("dump.bin");
        (await File.ReadAllBytesAsync(await download.PathAsync())).ShouldBe(content);
    }

    [Test]
    public async Task Export_Csv_ContainsCreatedTicket()
    {
        var title = UniqueTitle();
        await new LoginPage(Page).SignIn(Users.Customer);
        await new NewTicketPage(Page).Create(title);
        await Page.NavigateByMenu("export");

        var download = await Page.RunAndWaitForDownloadAsync(() => Page.GetByTestId("export-csv").ClickAsync());

        download.SuggestedFilename.ShouldBe("tickets.csv");
        var csv = await File.ReadAllTextAsync(await download.PathAsync());
        csv.ShouldStartWith("Id,Title,Owner,AssignedTo,Status");
        csv.ShouldContain($"\"{title}\",{Users.Customer},,New");
    }
}
