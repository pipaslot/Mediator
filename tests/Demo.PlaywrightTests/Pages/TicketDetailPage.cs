namespace Demo.PlaywrightTests.Pages;

internal class TicketDetailPage(IPage page)
{
    public ILocator Title => page.GetByTestId("ticket-title");

    public ILocator Status => page.GetByTestId("ticket-status");

    public ILocator CloseButton => page.GetByTestId("close");

    public ILocator EscalateButton => page.GetByTestId("escalate");

    public ILocator Escalated => page.GetByTestId("escalated");

    public ILocator CommentText => page.GetByTestId("comment-text");

    public ILocator AddCommentButton => page.GetByTestId("add-comment");

    public ILocator AddCommentReason => page.GetByTestId("add-comment-reason");

    public ILocator Comments => page.GetByTestId("comment");

    public ILocator Attachment(string fileName) => page.GetByTestId("attachments").GetByRole(AriaRole.Link, new() { Name = fileName });

    public ILocator CommentAttachments => page.GetByTestId("comment-attachments");

    public async Task AddComment(string text, params FilePayload[] attachments)
    {
        await CommentText.FillAsync(text);
        if (attachments.Length > 0)
        {
            await CommentAttachments.SetInputFilesAsync(attachments);
        }

        await AddCommentButton.ClickAsync();
        await Assertions.Expect(Comments.Filter(new() { HasText = text })).ToBeVisibleAsync();
    }
}
