using Demo.Contracts.Identity;
using Demo.Contracts.Tickets;
using Demo.Server.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;

namespace Demo.Server.Tests.Contracts.Identity;

/// <summary>
/// An action marked by <see cref="InternalPolicyAttribute"/> called as a root call: over HTTP by a signed-in member of the
/// staff, and in-process as a component running on the server calls it. Both are denied by the policy itself, no pipeline
/// registration is involved. The allowed nested call is covered by <see cref="Handlers.Tickets.TicketEscalateCommandHandlerTests"/>.
/// </summary>
public class InternalPolicyAttributeTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Execute_RootCallOverHttp_DeniedByPolicy()
    {
        await using var agent = host.CreateClient(Users.Agent);

        var response = await agent.Mediator.Execute(new TicketExternalSyncCommand(1));

        Assert.Contains(InternalPolicyAttribute.DenyReason, response.GetErrorMessage());
    }

    [Fact]
    public async Task Execute_RootCallInProcess_DeniedByPolicy()
    {
        await using var scope = host.ServerServices.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var response = await mediator.Execute(new TicketExternalSyncCommand(1));

        Assert.Contains(InternalPolicyAttribute.DenyReason, response.GetErrorMessage());
    }
}
