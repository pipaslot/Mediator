using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Middlewares;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Tests.E2E.Pipeline;

/// <summary>
/// Actions dispatched from two DI scopes, which is what two users of a Blazor Server application are. Compares the
/// scoped registration of <c>UseActionEvents()</c> with a singleton <see cref="ActionEventsMiddleware"/>.
/// <c>ActionEventsMiddlewareTests</c> covers the events themselves within a single scope.
/// </summary>
public class ActionEventsAcrossScopesTests
{
    [Fact]
    public async Task SingletonMiddleware_ActionDispatchedInAnotherScope_RaisesEventsInThisScope()
    {
        using var services = CreateServices(c => c.Use<ActionEventsMiddleware>(ServiceLifetime.Singleton));
        using var scope = services.CreateScope();
        using var otherScope = services.CreateScope();
        var raised = 0;
        scope.ServiceProvider.GetRequiredService<ActionEventsMiddleware>().ProcessingStarted += (_, _) => raised++;
        scope.ServiceProvider.GetRequiredService<ActionEventsMiddleware>().ProcessingCompleted += (_, _) => raised++;

        await Dispatch(otherScope, Task.CompletedTask);

        Assert.Equal(2, raised);
    }

    [Fact]
    public async Task SingletonMiddleware_ActionStillRunningInAnotherScope_DoesNotCompleteProcessing()
    {
        using var services = CreateServices(c => c.Use<ActionEventsMiddleware>(ServiceLifetime.Singleton));
        using var scope = services.CreateScope();
        using var otherScope = services.CreateScope();
        var completed = 0;
        scope.ServiceProvider.GetRequiredService<ActionEventsMiddleware>().ProcessingCompleted += (_, _) => completed++;
        var otherGate = new TaskCompletionSource();
        var otherTask = Dispatch(otherScope, otherGate.Task);

        await Dispatch(scope, Task.CompletedTask);

        Assert.Equal(0, completed);
        otherGate.SetResult();
        await otherTask;
    }

    [Fact]
    public async Task UseActionEvents_ActionDispatchedInAnotherScope_DoesNotRaiseEventsInThisScope()
    {
        using var services = CreateServices(c => c.UseActionEvents());
        using var scope = services.CreateScope();
        using var otherScope = services.CreateScope();
        var raised = 0;
        scope.ServiceProvider.GetRequiredService<ActionEventsMiddleware>().ProcessingStarted += (_, _) => raised++;
        scope.ServiceProvider.GetRequiredService<ActionEventsMiddleware>().ProcessingCompleted += (_, _) => raised++;

        await Dispatch(otherScope, Task.CompletedTask);

        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task UseActionEvents_ActionStillRunningInAnotherScope_CompletesProcessing()
    {
        using var services = CreateServices(c => c.UseActionEvents());
        using var scope = services.CreateScope();
        using var otherScope = services.CreateScope();
        var completed = 0;
        scope.ServiceProvider.GetRequiredService<ActionEventsMiddleware>().ProcessingCompleted += (_, _) => completed++;
        var otherGate = new TaskCompletionSource();
        var otherTask = Dispatch(otherScope, otherGate.Task);

        await Dispatch(scope, Task.CompletedTask);

        Assert.Equal(1, completed);
        otherGate.SetResult();
        await otherTask;
    }

    private static ServiceProvider CreateServices(System.Action<IMediatorConfigurator> setup)
    {
        return (ServiceProvider)Factory.CreateServiceProvider(c =>
        {
            c.AddHandlers([typeof(GatedMessageHandler)]);
            setup(c);
        });
    }

    private static Task<IMediatorResponse> Dispatch(IServiceScope scope, Task gate)
    {
        return scope.ServiceProvider.GetRequiredService<IMediator>().Dispatch(new GatedMessage(gate));
    }

    private record GatedMessage(Task Gate) : IMessage;

    private class GatedMessageHandler : IMessageHandler<GatedMessage>
    {
        public Task Handle(GatedMessage action, CancellationToken cancellationToken) => action.Gate;
    }
}
