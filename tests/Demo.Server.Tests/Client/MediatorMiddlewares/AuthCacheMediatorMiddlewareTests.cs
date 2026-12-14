using Demo.Client.MediatorMiddlewares;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using System.Security.Claims;

namespace Demo.Server.Tests.Client.MediatorMiddlewares;

/// <summary>
/// The UI asks <c>IsAuthorized</c> for the same action repeatedly, <see cref="AuthCacheMediatorMiddleware"/> answers the
/// repeated question from its cache. The cache key is the action compared by <c>Equals</c>, so only a record (or a class
/// overriding <c>Equals</c>) is ever answered from it, and two actions sharing a hash code never share a result. An answer depending on the state of data, and every answer after a change of
/// the identity, is evaluated again. Runs in-process, the same in the browser and in a circuit.
/// </summary>
public class AuthCacheMediatorMiddlewareTests : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly AsyncServiceScope _scope;
    private readonly TestAuthenticationStateProvider _authenticationState = new();
    private readonly PolicyEvaluations _evaluations = new();

    public AuthCacheMediatorMiddlewareTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<AuthenticationStateProvider>(_authenticationState);
        services.AddSingleton(_evaluations);
        services.AddMediator()
            .AddActions([typeof(RecordAction), typeof(ClassAction), typeof(StateDependentAction), typeof(CollidingAction)])
            .AddHandlers([typeof(RecordActionHandler), typeof(ClassActionHandler), typeof(StateDependentActionHandler), typeof(CollidingActionHandler)])
            .AddPipelineForAuthorizationRequest(p => p.Use<AuthCacheMediatorMiddleware>());
        _services = services.BuildServiceProvider();
        _scope = _services.CreateAsyncScope();
    }

    private IMediator Mediator => _scope.ServiceProvider.GetRequiredService<IMediator>();

    [Fact]
    public async Task IsAuthorized_EqualRecordActionTwice_EvaluatesPolicyOnce()
    {
        await Mediator.IsAuthorized(new RecordAction(1));

        await Mediator.IsAuthorized(new RecordAction(1));

        Assert.Equal(1, _evaluations.Count);
    }

    [Fact]
    public async Task IsAuthorized_EqualClassActionTwice_EvaluatesPolicyTwice()
    {
        await Mediator.IsAuthorized(new ClassAction { Id = 1 });

        await Mediator.IsAuthorized(new ClassAction { Id = 1 });

        Assert.Equal(2, _evaluations.Count);
    }

    [Fact]
    public async Task IsAuthorized_AfterIdentityChanged_EvaluatesPolicyAgain()
    {
        await Mediator.IsAuthorized(new RecordAction(1));
        _authenticationState.ChangeIdentity();

        await Mediator.IsAuthorized(new RecordAction(1));

        Assert.Equal(2, _evaluations.Count);
    }

    [Fact]
    public async Task IsAuthorized_PolicyDependingOnState_EvaluatesPolicyEveryTime()
    {
        await Mediator.IsAuthorized(new StateDependentAction(1));

        await Mediator.IsAuthorized(new StateDependentAction(1));

        Assert.Equal(2, _evaluations.Count);
    }

    [Fact]
    public async Task IsAuthorized_DifferentActionWithSameHashCode_EvaluatesItsOwnPolicy()
    {
        await Mediator.IsAuthorized(new CollidingAction(CollidingAction.AllowedId));

        var result = await Mediator.IsAuthorized(new CollidingAction(2));

        Assert.False(result);
    }

    [Fact]
    public async Task IsAuthorized_CacheFull_StartsOver()
    {
        for (var id = 0; id <= AuthCacheMediatorMiddleware.MaxEntries; id++)
        {
            await Mediator.IsAuthorized(new RecordAction(id));
        }

        await Mediator.IsAuthorized(new RecordAction(0));

        Assert.Equal(AuthCacheMediatorMiddleware.MaxEntries + 2, _evaluations.Count);
    }

    public void Dispose()
    {
        _scope.Dispose();
        _services.Dispose();
    }

    private sealed class PolicyEvaluations
    {
        public int Count { get; set; }
    }

    private sealed class TestAuthenticationStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal()));
        }

        public void ChangeIdentity()
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
    }

    private record RecordAction(int Id) : IRequest<string>;

    /// <summary>Equal by value, but without a value based <c>GetHashCode</c></summary>
    private class ClassAction : IRequest<string>
    {
        public int Id { get; init; }
    }

    private record StateDependentAction(int Id) : IRequest<string>;

    /// <summary>Every instance has the same hash code, only <c>Equals</c> tells them apart</summary>
    private record CollidingAction(int Id) : IRequest<string>
    {
        public const int AllowedId = 1;

        public override int GetHashCode() => 0;
    }

    private static Rule IdentityRule() => new("Role", "Tester", RuleOutcome.Allow, RuleScope.Identity);

    private class RecordActionHandler(PolicyEvaluations evaluations) : IRequestHandler<RecordAction, string>, IHandlerAuthorization<RecordAction>
    {
        public IPolicy Authorize(RecordAction action)
        {
            evaluations.Count++;
            return new RuleSet(IdentityRule());
        }

        public Task<string> Handle(RecordAction action, CancellationToken cancellationToken) => Task.FromResult("record");
    }

    private class ClassActionHandler(PolicyEvaluations evaluations) : IRequestHandler<ClassAction, string>, IHandlerAuthorization<ClassAction>
    {
        public IPolicy Authorize(ClassAction action)
        {
            evaluations.Count++;
            return new RuleSet(IdentityRule());
        }

        public Task<string> Handle(ClassAction action, CancellationToken cancellationToken) => Task.FromResult("class");
    }

    private class StateDependentActionHandler(PolicyEvaluations evaluations)
        : IRequestHandler<StateDependentAction, string>, IHandlerAuthorization<StateDependentAction>
    {
        public IPolicy Authorize(StateDependentAction action)
        {
            evaluations.Count++;
            return new RuleSet(Rule.Allow("The ticket is open."));
        }

        public Task<string> Handle(StateDependentAction action, CancellationToken cancellationToken) => Task.FromResult("state");
    }

    private class CollidingActionHandler(PolicyEvaluations evaluations)
        : IRequestHandler<CollidingAction, string>, IHandlerAuthorization<CollidingAction>
    {
        public IPolicy Authorize(CollidingAction action)
        {
            evaluations.Count++;
            var outcome = action.Id == CollidingAction.AllowedId ? RuleOutcome.Allow : RuleOutcome.Deny;
            return new RuleSet(new Rule("Role", "Tester", outcome, RuleScope.Identity));
        }

        public Task<string> Handle(CollidingAction action, CancellationToken cancellationToken) => Task.FromResult("colliding");
    }
}
