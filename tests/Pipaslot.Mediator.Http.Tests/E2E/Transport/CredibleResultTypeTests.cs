using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using Pipaslot.Mediator.Middlewares;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// A server middleware adds its own object to the results, next to the handler's result. With credible result checking
/// enabled on the client, the response is accepted only if that extra type was allowed through
/// <c>AddCredibleResultType</c>. The handler's own result type is credible automatically, see <see cref="RoundTripTests"/>.
/// </summary>
public class CredibleResultTypeTests
{
    [Fact]
    public async Task Execute_ExtraResultTypeNotCredible_ClientRejectsResponse()
    {
        await using var host = await StartHost(allowAudit: false);

        var response = await host.Client.Execute(new AuditedRequest());

        Assert.True(response.Failure);
    }

    [Fact]
    public async Task Execute_ExtraResultTypeCredible_ClientReceivesBothResults()
    {
        await using var host = await StartHost(allowAudit: true);

        var response = await host.Client.Execute(new AuditedRequest());

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal("done", response.Result);
        Assert.Equal("alice", Assert.Single(response.Results.OfType<AuditInfo>()).ChangedBy);
    }

    private static Task<MediatorTestHost> StartHost(bool allowAudit)
    {
        return MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(AuditedRequest)])
                .AddHandlers([typeof(AuditedRequestHandler)])
                .Use<AuditMiddleware>(),
            client: c => c.AddActions([typeof(AuditedRequest)]),
            clientOptions: o =>
            {
                o.DeserializeOnlyCredibleResultTypes = true;
                if (allowAudit)
                {
                    o.AddCredibleResultType<AuditInfo>();
                }
            });
    }

    private record AuditedRequest : IRequest<string>;

    private record AuditInfo(string ChangedBy);

    private class AuditedRequestHandler : IRequestHandler<AuditedRequest, string>
    {
        public Task<string> Handle(AuditedRequest action, CancellationToken cancellationToken) => Task.FromResult("done");
    }

    private class AuditMiddleware : IMediatorMiddleware
    {
        public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
        {
            await next(context);
            context.AddResult(new AuditInfo("alice"));
        }
    }
}
