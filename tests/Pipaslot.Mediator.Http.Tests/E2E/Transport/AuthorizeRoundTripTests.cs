using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// The client asks the server whether an action would be authorized (<c>IMediator.Authorize</c> / <c>IsAuthorized</c>)
/// without executing it. The anonymous request has no identity, so the handler's policy alone decides the outcome, and
/// the response travels back as <see cref="AuthorizeRequestResponse"/> over the real transport.
/// </summary>
public class AuthorizeRoundTripTests
{
    [Fact]
    public async Task Execute_AuthorizeRequest_Succeeds()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new AuthorizeRequest(new PublicRequest()));

        Assert.True(response.Success, response.GetErrorMessage());
    }

    [Fact]
    public async Task Authorize_AnonymousPolicy_ReturnsAllowWithStaticIdentity()
    {
        await using var host = await StartHost();

        var response = await host.Client.Authorize(new PublicRequest());

        Assert.Equal(AccessType.Allow, response.Access);
        Assert.True(response.IsIdentityStatic);
    }

    [Fact]
    public async Task Authorize_AuthenticatedPolicyWithoutIdentity_ReturnsDeny()
    {
        await using var host = await StartHost();

        var response = await host.Client.Authorize(new ProtectedRequest());

        Assert.Equal(AccessType.Deny, response.Access);
    }

    [Fact]
    public async Task IsAuthorized_AuthenticatedPolicyWithoutIdentity_ReturnsFalse()
    {
        await using var host = await StartHost();

        var allowed = await host.Client.IsAuthorized(new ProtectedRequest());

        Assert.False(allowed);
    }

    private static Task<MediatorTestHost> StartHost()
    {
        return MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(PublicRequest), typeof(ProtectedRequest)])
                .AddHandlers([typeof(PublicRequestHandler), typeof(ProtectedRequestHandler)]),
            client: c => c.AddActions([typeof(PublicRequest), typeof(ProtectedRequest)]));
    }

    private record PublicRequest : IRequest<string>;

    private record ProtectedRequest : IRequest<string>;

    [AnonymousPolicy]
    private class PublicRequestHandler : IRequestHandler<PublicRequest, string>
    {
        public Task<string> Handle(PublicRequest action, CancellationToken cancellationToken) => Task.FromResult("public");
    }

    [AuthenticatedPolicy]
    private class ProtectedRequestHandler : IRequestHandler<ProtectedRequest, string>
    {
        public Task<string> Handle(ProtectedRequest action, CancellationToken cancellationToken) => Task.FromResult("protected");
    }
}
