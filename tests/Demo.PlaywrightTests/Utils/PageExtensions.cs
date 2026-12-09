namespace Demo.PlaywrightTests.Utils;

internal static class PageExtensions
{
    public static ILocator RenderModeBadge(this IPage page) => page.GetByTestId("render-mode-badge");

    /// <summary>
    /// Waits until the components are interactive in any render mode. Input into the prerendered HTML before that is
    /// silently lost.
    /// </summary>
    public static Task WaitForInteractive(this IPage page) =>
        page.Locator("[data-testid=render-mode-badge][data-interactive=true]").WaitForAsync(new() { Timeout = 60_000 });

    public static async Task GotoInteractive(this IPage page, string relativeUrl)
    {
        await page.GotoAsync(relativeUrl);
        await page.WaitForInteractive();
    }

    /// <summary>Click on a link of the menu, which keeps the running circuit or WebAssembly runtime</summary>
    public static Task NavigateByMenu(this IPage page, string href) => page.Locator($"a.nav-link[href='{href}']").ClickAsync();

    public static ILocator Toast(this IPage page, string text) => page.Locator(".toast-container .toast").Filter(new() { HasText = text });

    public static ILocator Error(this IPage page) => page.GetByTestId("error");

    /// <summary>A message of a form field, validated in the browser before sending</summary>
    public static ILocator ValidationMessage(this IPage page) => page.Locator(".validation-message");
}
