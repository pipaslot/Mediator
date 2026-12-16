using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Middlewares;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Tests.E2E.ActionTypes;

/// <summary>
/// Actions declared through the built-in CQRS naming (<see cref="ICommand"/>, <see cref="ICommand{TResult}"/>,
/// <see cref="IQuery{TResult}"/>) reach their handlers, and the non-generic markers select middlewares for all commands
/// or all queries without matching the other family or <see cref="IMessage"/>/<see cref="IRequest"/>.
/// </summary>
public class CommandQueryActionTypesTests
{
    [Fact]
    public async Task Dispatch_Command_HandlerIsExecuted()
    {
        var (sut, tracker) = Create(_ => { });

        var response = await sut.Dispatch(new FakeCommand());

        Assert.True(response.Success);
        Assert.Equal([nameof(FakeCommandHandler)], tracker.Calls);
    }

    [Fact]
    public async Task Execute_CommandWithResult_ReturnsHandlerResult()
    {
        var (sut, _) = Create(_ => { });

        var response = await sut.Execute(new FakeCommandWithResult());

        Assert.Equal(42, response.Result);
    }

    [Fact]
    public async Task Execute_Query_ReturnsHandlerResult()
    {
        var (sut, _) = Create(_ => { });

        var response = await sut.Execute(new FakeQuery());

        Assert.Equal("query", response.Result);
    }

    [Theory]
    [InlineData(typeof(FakeCommand), true)]
    [InlineData(typeof(FakeCommandWithResult), true)]
    [InlineData(typeof(FakeQuery), false)]
    [InlineData(typeof(ValidActions.NopMessage), false)]
    public async Task UseWhenActionCommand_Action_MiddlewareRunsOnlyForCommands(Type actionType, bool expected)
    {
        var (sut, tracker) = Create(c => c.UseWhenAction<ICommand, TrackingMiddleware>());

        await sut.Dispatch((IMediatorAction)Activator.CreateInstance(actionType)!);

        Assert.Equal(expected, tracker.Calls.Contains(nameof(TrackingMiddleware)));
    }

    [Theory]
    [InlineData(typeof(FakeQuery), true)]
    [InlineData(typeof(FakeCommandWithResult), false)]
    [InlineData(typeof(ValidActions.NopRequest), false)]
    public async Task UseWhenActionQuery_Action_MiddlewareRunsOnlyForQueries(Type actionType, bool expected)
    {
        var (sut, tracker) = Create(c => c.UseWhenAction<IQuery, TrackingMiddleware>());

        await sut.Dispatch((IMediatorAction)Activator.CreateInstance(actionType)!);

        Assert.Equal(expected, tracker.Calls.Contains(nameof(TrackingMiddleware)));
    }

    private static (IMediator Mediator, Tracker Tracker) Create(Action<IMediatorConfigurator> setup)
    {
        var tracker = new Tracker();
        var services = Factory.CreateServiceProvider((c, sc) =>
        {
            sc.AddSingleton(tracker);
            c.AddHandlers([
                typeof(FakeCommandHandler), typeof(FakeCommandWithResultHandler), typeof(FakeQueryHandler),
                typeof(ValidActions.NopMesageHandler), typeof(ValidActions.NopRequestHandler)
            ]);
            setup(c);
        });
        return (services.GetRequiredService<IMediator>(), tracker);
    }

    private class Tracker
    {
        public List<string> Calls { get; } = [];
    }

    private class TrackingMiddleware(Tracker tracker) : IMediatorMiddleware
    {
        public Task Invoke(MediatorContext context, MiddlewareDelegate next)
        {
            tracker.Calls.Add(nameof(TrackingMiddleware));
            return next(context);
        }
    }

    private class FakeCommand : ICommand;

    private class FakeCommandHandler(Tracker tracker) : ICommandHandler<FakeCommand>
    {
        public Task Handle(FakeCommand action, CancellationToken cancellationToken)
        {
            tracker.Calls.Add(nameof(FakeCommandHandler));
            return Task.CompletedTask;
        }
    }

    private class FakeCommandWithResult : ICommand<int>;

    private class FakeCommandWithResultHandler : ICommandHandler<FakeCommandWithResult, int>
    {
        public Task<int> Handle(FakeCommandWithResult action, CancellationToken cancellationToken) => Task.FromResult(42);
    }

    private class FakeQuery : IQuery<string>;

    private class FakeQueryHandler : IQueryHandler<FakeQuery, string>
    {
        public Task<string> Handle(FakeQuery action, CancellationToken cancellationToken) => Task.FromResult("query");
    }
}
