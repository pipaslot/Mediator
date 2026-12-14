namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// Data loaded during prerendering is handed over to the interactive component instead of being requested again
/// </summary>
public class PersistentStateTests : BaseTest
{
    [Test]
    public async Task TicketList_PrerenderedThenInteractive_NotLoadedTwice()
    {
        Skip.Unless(TestSettings.Prerender, "Prerendering only, without it there is no state to hand over");
        await new LoginPage(Page).SignIn(Users.Customer);

        await Page.GotoInteractive("");

        await Expect(Page.GetByTestId("ticket-list")).ToHaveAttributeAsync("data-source", "persisted-state");
    }
}
