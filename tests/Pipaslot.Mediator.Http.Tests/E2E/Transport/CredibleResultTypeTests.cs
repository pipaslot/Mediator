using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using Pipaslot.Mediator.Http.Configuration;
using System;
using Pipaslot.Mediator.Middlewares;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// Credible result checking is enabled on the client by default. A server middleware adds its own object to the results,
/// next to the handler's result, and the response is accepted only if that extra type was allowed through
/// <c>AddCredibleResultType</c>. The handler's own result type is credible only when its action is registered on the
/// client, see also <see cref="RoundTripTests"/>.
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

    [Fact]
    public async Task Execute_ActionNotRegisteredOnClient_ClientRejectsResponse()
    {
        await using var host = await StartObjectResultHost(registerOnClient: false);

        var response = await host.Client.Execute(new ObjectResultRequest());

        Assert.True(response.Failure);
        Assert.Contains(typeof(ObjectResult).FullName!, response.GetErrorMessage());
    }

    [Fact]
    public async Task Execute_ActionNotRegisteredOnClientAndCheckDisabled_ClientReceivesResult()
    {
        await using var host = await StartObjectResultHost(registerOnClient: false, o => o.DeserializeOnlyCredibleResultTypes = false);

        var response = await host.Client.Execute(new ObjectResultRequest());

        Assert.True(response.Success, response.GetErrorMessage());
    }

    [Fact]
    public async Task Execute_ActionRegisteredOnClient_ClientReceivesResult()
    {
        await using var host = await StartObjectResultHost(registerOnClient: true);

        var response = await host.Client.Execute(new ObjectResultRequest());

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal(7, response.Result.Value);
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
                if (allowAudit)
                {
                    o.AddCredibleResultType<AuditInfo>();
                }
            });
    }

    private static Task<MediatorTestHost> StartObjectResultHost(bool registerOnClient,
        Action<ClientMediatorOptions>? clientOptions = null)
    {
        return MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(ObjectResultRequest)])
                .AddHandlers([typeof(ObjectResultRequestHandler)]),
            client: c =>
            {
                if (registerOnClient)
                {
                    c.AddActions([typeof(ObjectResultRequest)]);
                }
            },
            clientOptions: clientOptions);
    }

    private record ObjectResultRequest : IRequest<ObjectResult>;

    private record ObjectResult(int Value);

    private class ObjectResultRequestHandler : IRequestHandler<ObjectResultRequest, ObjectResult>
    {
        public Task<ObjectResult> Handle(ObjectResultRequest action, CancellationToken cancellationToken) => Task.FromResult(new ObjectResult(7));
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
