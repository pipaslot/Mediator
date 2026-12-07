using Demo.Contracts.Tickets;
using System.Text.RegularExpressions;

namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// Signing out ends the session on the server, not only in the browser tab which signed out
/// </summary>
public class SignOutTests : BaseTest
{
    [Test]
    public async Task SignOut_ReplayedCookie_Rejected()
    {
        await new LoginPage(Page).SignIn(Users.Customer);
        // Holds a copy of the cookie from before the sign out
        await using var client = await MediatorClient.For(Page);
        (await client.Mediator.Execute(new TicketListQuery())).Success.ShouldBeTrue();

        await new LoginPage(Page).SignOut();

        var response = await client.Mediator.Execute(new TicketListQuery());
        response.Success.ShouldBeFalse();
    }

    [Test]
    public async Task SignOut_OtherTabInServerMode_CircuitLosesIdentity()
    {
        Skip.Unless(TestSettings.RenderMode == DemoRenderMode.Server, "Server mode only, a WebAssembly tab is rejected by the endpoint instead");
        await new LoginPage(Page).SignIn(Users.Customer);
        var otherTab = await Page.Context.NewPageAsync();
        await otherTab.GotoInteractive("");

        await new LoginPage(Page).SignOut();

        // The circuit revalidates the session every 10 seconds
        await Expect(otherTab).ToHaveURLAsync(new Regex("/Account/Login"), new() { Timeout = 30_000 });
    }
}
