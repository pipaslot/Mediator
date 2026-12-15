using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Benchmarks.Actions;

namespace Pipaslot.Mediator.Benchmarks;

/// <summary>
/// Measure an overall mediator performance for in-process use-case without networking
/// </summary>
/// <remarks>
/// <c>*Unhandled</c> methods return the result or rethrow, while <c>Dispatch</c>/<c>Execute</c> wrap the outcome into
/// <see cref="IMediatorResponse"/> and translate exceptions, which is the path recommended for UI callers.
/// </remarks>
[MemoryDiagnoser]
public class MediatorCore
{
    private IMediator _mediatorWithContextAccessor = null!;
    private IMediator _mediatorMinimal = null!;
    private readonly MessageAction _message = new();
    private readonly RequestAction _request = new("Hello World");
    private readonly RequestAction1 _authenticatedRequest = new("Hello World");
    private readonly ThrowingAction _throwingRequest = new();

    [GlobalSetup]
    public async Task GlobalSetup()
    {
        _mediatorWithContextAccessor = CreateMediator(true);
        _mediatorMinimal = CreateMediator(false);

        var failure = await RequestHandledThrowing();
        if (failure.Success)
        {
            throw new InvalidOperationException($"{nameof(RequestHandledThrowing)} does not measure a failed call.");
        }
    }

    private IMediator CreateMediator(bool addContextAccessor)
    {
        var services = new ServiceCollection();
        services.AddMediator(addContextAccessor)
            .AddActions([typeof(MessageAction), typeof(RequestAction), typeof(RequestAction1), typeof(ThrowingAction)])
            .AddHandlers([typeof(MessageActionHandler), typeof(RequestActionHandler), typeof(RequestAction1Handler), typeof(ThrowingActionHandler)])
            .UseWhenAction<RequestAction1>(m => m.UseAuthorization());

        var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IMediator>();
    }

    [Benchmark(Baseline = true)]
    public Task Message()
    {
        return _mediatorMinimal.DispatchUnhandled(_message);
    }

    [Benchmark]
    public Task Request()
    {
        return _mediatorMinimal.ExecuteUnhandled(_request);
    }
    
    [Benchmark]
    public Task MessageWithContextAccessor()
    {
        return _mediatorWithContextAccessor.DispatchUnhandled(_message);
    }

    [Benchmark]
    public Task RequestWithContextAccessor()
    {
        return _mediatorWithContextAccessor.ExecuteUnhandled(_request);
    }

    [Benchmark]
    public Task RequestWithAuthentication()
    {
        return _mediatorMinimal.ExecuteUnhandled(_authenticatedRequest);
    }

    [Benchmark]
    public Task MessageHandled()
    {
        return _mediatorMinimal.Dispatch(_message);
    }

    [Benchmark]
    public Task RequestHandled()
    {
        return _mediatorMinimal.Execute(_request);
    }

    /// <summary>
    /// The handler throws and <c>Execute</c> turns the exception into a failed response, the typical error path of a UI call.
    /// </summary>
    [Benchmark]
    public Task<IMediatorResponse<string>> RequestHandledThrowing()
    {
        return _mediatorMinimal.Execute(_throwingRequest);
    }

    private record ThrowingAction : IMediatorAction<string>;

    private class ThrowingActionHandler : IMediatorHandler<ThrowingAction, string>
    {
        public Task<string> Handle(ThrowingAction action, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("Handler failure");
        }
    }
}
