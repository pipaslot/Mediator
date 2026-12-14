namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// Guards that the application really runs in the render mode the tests were told to verify
/// </summary>
public class RenderModeTests : BaseTest
{
    [Test]
    public async Task RenderModeBadge_ConfiguredMode_MatchesRuntimeRenderer()
    {
        // The first visit of the Auto mode runs on the server, while the WebAssembly runtime is downloading
        var renderer = TestSettings.RenderMode == DemoRenderMode.WebAssembly ? "WebAssembly" : "Server";

        await new LoginPage(Page).SignIn(Users.Customer);

        var badge = Page.RenderModeBadge();
        await Expect(badge).ToHaveAttributeAsync("data-render-mode", TestSettings.RenderMode.ToString());
        await Expect(badge).ToHaveAttributeAsync("data-prerender", TestSettings.Prerender ? "true" : "false");
        await Expect(badge).ToHaveAttributeAsync("data-renderer", renderer);
    }
}
