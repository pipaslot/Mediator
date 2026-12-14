namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// A comment carries several attachments, sent as several streams of one multipart request from the browser (or as
/// in-process streams in the Server mode). Each of them is downloaded back unchanged. A single attachment of a new ticket
/// is covered by <see cref="DownloadTests"/>.
/// </summary>
public class CommentAttachmentsTests : BaseTest
{
    [Test]
    public async Task AddComment_TwoAttachments_BothDownloadUnchanged()
    {
        var title = UniqueTitle();
        var first = new FilePayload { Name = "first.bin", MimeType = "application/octet-stream", Buffer = Enumerable.Range(0, 70_000).Select(i => (byte)i).ToArray() };
        var second = new FilePayload { Name = "second.txt", MimeType = "text/plain", Buffer = "second attachment"u8.ToArray() };
        await new LoginPage(Page).SignIn(Users.Customer);
        var list = await new NewTicketPage(Page).Create(title);
        var detail = await list.Open(title);

        await detail.AddComment("Logs attached", first, second);

        foreach (var file in new[] { first, second })
        {
            var download = await Page.RunAndWaitForDownloadAsync(() => detail.Attachment(file.Name).ClickAsync());
            (await File.ReadAllBytesAsync(await download.PathAsync())).ShouldBe(file.Buffer);
        }
    }
}
