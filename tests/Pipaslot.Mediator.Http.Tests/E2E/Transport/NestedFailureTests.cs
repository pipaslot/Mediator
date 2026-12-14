using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// A server handler calls a nested action through <see cref="IMediator.ExecuteUnhandled{TResult}"/> and the nested handler
/// throws. Whether the parent lets the exception escape or catches it decides what the client sees. A failure in the
/// root handler itself is covered by <see cref="UnhandledServerFailureTests"/>.
/// </summary>
public class NestedFailureTests
{
    private const string InternalDetail = "Nested internal detail";

    [Fact]
    public async Task Execute_ParentLetsNestedExceptionEscape_ClientReceivesGenericFailure()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new Parent(CatchNested: false));

        Assert.True(response.Failure);
        Assert.Equal(Mediator.GenericErrorMessage, response.GetErrorMessage());
    }

    [Fact]
    public async Task Execute_ParentCatchesNestedException_ClientReceivesParentResult()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new Parent(CatchNested: true));

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal("recovered", response.Result);
    }

    private static Task<MediatorTestHost> StartHost()
    {
        return MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(Parent), typeof(Child)])
                .AddHandlers([typeof(ParentHandler), typeof(ChildHandler)]),
            client: c => c.AddActions([typeof(Parent)]));
    }

    private record Parent(bool CatchNested) : IRequest<string>;

    private record Child : IRequest<string>;

    private class ParentHandler(IMediator mediator) : IRequestHandler<Parent, string>
    {
        public async Task<string> Handle(Parent action, CancellationToken cancellationToken)
        {
            if (!action.CatchNested)
            {
                return await mediator.ExecuteUnhandled(new Child(), cancellationToken);
            }

            try
            {
                return await mediator.ExecuteUnhandled(new Child(), cancellationToken);
            }
            catch (InvalidOperationException)
            {
                return "recovered";
            }
        }
    }

    private class ChildHandler : IRequestHandler<Child, string>
    {
        public Task<string> Handle(Child action, CancellationToken cancellationToken)
            => throw new InvalidOperationException(InternalDetail);
    }
}
