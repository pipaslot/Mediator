using Pipaslot.Mediator;

namespace Demo.PlaywrightTests.Tests;

/// <summary>
/// A WebAssembly client cached in the browser from before a deploy (likely in the Auto mode) sends an action the server no
/// longer knows. The running Demo answers with a failure naming the type instead of a generic server error, so the cause is
/// visible. The action is defined in this test assembly, which the server process never loads.
/// </summary>
public class StaleClientTests : BaseTest
{
    [Test]
    public async Task Execute_ActionUnknownToServer_FailureNamesTheType()
    {
        await new LoginPage(Page).SignIn(Users.Customer);
        await using var client = await MediatorClient.For(Page, c => c.AddActions([typeof(RemovedQuery)]));

        var response = await client.Mediator.Execute(new RemovedQuery());

        response.Success.ShouldBeFalse();
        response.GetErrorMessage().ShouldContain(nameof(RemovedQuery));
    }

    private record RemovedQuery : IRequest<string>;
}
