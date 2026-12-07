namespace Demo.PlaywrightTests;

public static class AssemblyTestSetup
{
    [Before(TestSession)]
    public static void InstallPlaywright()
    {
        // Downloads the browser on the first run; a no-op once it is installed
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Playwright install exited with code {exitCode}");
        }

        // The first load of the WebAssembly runtime on a busy build agent takes longer than the default 5 seconds
        Assertions.SetDefaultExpectTimeout(15_000);
    }
}
