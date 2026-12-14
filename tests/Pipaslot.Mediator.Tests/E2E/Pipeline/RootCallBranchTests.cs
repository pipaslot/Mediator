using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Middlewares;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Tests.E2E.Pipeline;

/// <summary>
/// A middleware registered by <c>UseWhenRootCall</c> runs for the outermost call and is skipped by a call nested in a handler.
/// Unlike <see cref="DirectCallProtectionTests"/>, which fails the root call of a protected action, this only decides whether
/// a middleware joins the pipeline.
/// </summary>
public class RootCallBranchTests
{
    [Fact]
    public async Task Dispatch_NestedCall_RunsMiddlewareForRootCallOnly()
    {
        var (mediator, calls) = CreateMediator(addContextAccessor: true);

        await mediator.DispatchUnhandled(new RootAction());

        Assert.Equal([typeof(RootAction)], calls.ActionTypes);
    }

    [Fact]
    public async Task Dispatch_NestedCallWithoutContextAccessor_RunsMiddlewareForEveryCall()
    {
        var (mediator, calls) = CreateMediator(addContextAccessor: false);

        await mediator.DispatchUnhandled(new RootAction());

        Assert.Equal([typeof(RootAction), typeof(NestedAction)], calls.ActionTypes);
    }

    [Fact]
    public async Task Dispatch_NestedActionCalledDirectly_RunsMiddleware()
    {
        var (mediator, calls) = CreateMediator(addContextAccessor: true);

        await mediator.DispatchUnhandled(new NestedAction());

        Assert.Equal([typeof(NestedAction)], calls.ActionTypes);
    }

    private static (IMediator Mediator, RecordedCalls Calls) CreateMediator(bool addContextAccessor)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<RecordedCalls>();
        services.AddMediator(addContextAccessor: addContextAccessor)
            .AddActions([typeof(RootAction), typeof(NestedAction)])
            .AddHandlers([typeof(RootActionHandler), typeof(NestedActionHandler)])
            .UseWhenRootCall<RecordingMiddleware>();
        var provider = services.BuildServiceProvider();
        return (provider.GetRequiredService<IMediator>(), provider.GetRequiredService<RecordedCalls>());
    }

    private sealed class RecordedCalls
    {
        public List<Type> ActionTypes { get; } = [];
    }

    private sealed class RecordingMiddleware(RecordedCalls calls) : IMediatorMiddleware
    {
        public Task Invoke(MediatorContext context, MiddlewareDelegate next)
        {
            calls.ActionTypes.Add(context.Action.GetType());
            return next(context);
        }
    }

    private sealed class RootAction : IMediatorAction;

    private sealed class NestedAction : IMediatorAction;

    private sealed class RootActionHandler(IMediator mediator) : IMediatorHandler<RootAction>
    {
        public Task Handle(RootAction action, CancellationToken cancellationToken)
        {
            return mediator.DispatchUnhandled(new NestedAction(), cancellationToken);
        }
    }

    private sealed class NestedActionHandler : IMediatorHandler<NestedAction>
    {
        public Task Handle(NestedAction action, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
