namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// Toasts and the spinner of one user never show up in the browser of another user. Matters in the Server mode, where
/// the components of all users run in one process: the UI middlewares have to keep their state per circuit.
/// Unlike <see cref="DataIsolationTests"/>, which checks access to the data, this checks the shared UI state.
/// </summary>
public class UiStateIsolationTests : BaseTest
{
    [Test]
    public async Task CreateTicket_OtherUserSignedIn_OtherUserSeesNoToastNorSpinner()
    {
        var title = UniqueTitle();
        var agentPage = await NewBrowserPage();
        await new LoginPage(agentPage).SignIn(Users.Agent);
        await RecordUiIndicators(agentPage);
        await new LoginPage(Page).SignIn(Users.Customer);

        await new NewTicketPage(Page).Create(title);

        await Expect(Page.Toast("was created").First).ToBeVisibleAsync();
        (await agentPage.EvaluateAsync<int>("window.__uiIndicators")).ShouldBe(0);
    }

    /// <summary>
    /// Counts every toast and spinner rendered into the page from now on, even one hidden again before an assertion could see it
    /// </summary>
    private static Task RecordUiIndicators(IPage page) => page.EvaluateAsync("""
        () => {
            window.__uiIndicators = 0;
            new MutationObserver(mutations => {
                for (const mutation of mutations) {
                    for (const node of mutation.addedNodes) {
                        if (node instanceof Element && (node.matches('.toast, .spinner') || node.querySelector('.toast, .spinner'))) {
                            window.__uiIndicators++;
                        }
                    }
                }
            }).observe(document.body, { childList: true, subtree: true });
        }
        """);
}
