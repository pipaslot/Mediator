namespace Demo.PlaywrightTests.Utils;

/// <summary>
/// Where the tested application runs and how it is configured. Environment variables <c>E2E__BaseUrl</c>,
/// <c>E2E__RenderMode</c> (<c>Server</c>, <c>WebAssembly</c>, <c>Auto</c>) and <c>E2E__Prerender</c> must match
/// the running application. The defaults match its first launch profile.
/// </summary>
internal static class TestSettings
{
    public static string BaseUrl { get; } = Read("E2E__BaseUrl", "http://localhost:5000").TrimEnd('/');

    public static DemoRenderMode RenderMode { get; } = Enum.Parse<DemoRenderMode>(Read("E2E__RenderMode", "WebAssembly"), true);

    public static bool Prerender { get; } = bool.Parse(Read("E2E__Prerender", "true"));

    private static string Read(string variable, string defaultValue)
    {
        return Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value ? value.Trim() : defaultValue;
    }
}

internal enum DemoRenderMode
{
    Server,
    WebAssembly,
    Auto
}
