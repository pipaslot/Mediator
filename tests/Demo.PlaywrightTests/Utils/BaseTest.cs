using TUnit.Playwright;

namespace Demo.PlaywrightTests.Utils;

/// <summary>
/// Base of all UI tests: a fresh browser context per test against <see cref="TestSettings.BaseUrl"/> and a trace with
/// a screenshot of failed tests (<c>playwright-artifacts/</c> in the output directory).
/// All tests share the in-memory data of the application, so every test creates its own tickets.
/// </summary>
[CaptureOnFailure("playwright-artifacts")]
public abstract class BaseTest : PageTest
{
    private readonly List<IBrowserContext> _extraContexts = [];

    public override BrowserNewContextOptions ContextOptions(TestContext testContext) => CreateContextOptions();

    /// <summary>
    /// A second, independent browser (own cookies), to sign in as another user while <see cref="PageTest.Page"/> stays signed in
    /// </summary>
    protected async Task<IPage> NewBrowserPage()
    {
        var context = await Browser.NewContextAsync(CreateContextOptions());
        _extraContexts.Add(context);
        return await context.NewPageAsync();
    }

    protected static string UniqueTitle() => $"PW-{Guid.NewGuid():N}";

    [After(Test)]
    public async Task CloseExtraContexts()
    {
        foreach (var context in _extraContexts)
        {
            await context.CloseAsync();
        }
    }

    private static BrowserNewContextOptions CreateContextOptions() => new()
    {
        BaseURL = TestSettings.BaseUrl,
        Locale = "en-US",
        ViewportSize = new() { Width = 1600, Height = 1000 }
    };
}
