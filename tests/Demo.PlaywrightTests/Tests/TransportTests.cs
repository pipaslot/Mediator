using System.Collections.Concurrent;
using Demo.Contracts;

namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// The same pages call the mediator in-process or over HTTP, depending on where they run
/// </summary>
public class TransportTests : BaseTest
{
    [Test]
    public async Task Transport_ServerMode_NoMediatorHttpRequests()
    {
        Skip.Unless(TestSettings.RenderMode == DemoRenderMode.Server, "Server mode only");
        var requests = WatchMediatorRequests();
        await new LoginPage(Page).SignIn(Users.Customer);

        await UseTheApplication();

        requests.ShouldBeEmpty();
    }

    [Test]
    public async Task Transport_WebAssemblyMode_UsesMediatorEndpoint()
    {
        Skip.Unless(TestSettings.RenderMode == DemoRenderMode.WebAssembly, "WebAssembly mode only");
        var requests = WatchMediatorRequests();
        await new LoginPage(Page).SignIn(Users.Customer);

        await UseTheApplication();

        requests.ShouldNotBeEmpty();
    }

    [Test]
    public async Task Transport_AutoMode_SwitchesToMediatorEndpointOnNextVisit()
    {
        Skip.Unless(TestSettings.RenderMode == DemoRenderMode.Auto, "Auto mode only");
        var requests = WatchMediatorRequests();
        await new LoginPage(Page).SignIn(Users.Customer);
        await UseTheApplication();
        requests.ShouldBeEmpty();
        // Blazor marks the finished download of the WebAssembly runtime, which is then used by the next page load
        await Page.WaitForFunctionAsync(
            "() => Object.keys(localStorage).some(key => key.startsWith('blazor-resource-hash'))",
            null,
            new() { Timeout = 60_000 });

        await Page.ReloadAsync();
        await Page.WaitForInteractive();
        await UseTheApplication();

        await Expect(Page.RenderModeBadge()).ToHaveAttributeAsync("data-renderer", "WebAssembly");
        requests.ShouldNotBeEmpty();
    }

    private ConcurrentQueue<string> WatchMediatorRequests()
    {
        var requests = new ConcurrentQueue<string>();
        Page.Request += (_, request) =>
        {
            if (new Uri(request.Url).AbsolutePath.Equals("/" + Constants.CustomMediatorUrl.TrimStart('/'), StringComparison.OrdinalIgnoreCase))
            {
                requests.Enqueue($"{request.Method} {request.Url}");
            }
        };
        return requests;
    }

    /// <summary>A command and two queries. No file download, which is a HTTP GET in every mode.</summary>
    private async Task UseTheApplication()
    {
        var title = UniqueTitle();
        var list = await new NewTicketPage(Page).Create(title);
        var detail = await list.Open(title);
        await detail.AddComment("Any news?");
    }
}
