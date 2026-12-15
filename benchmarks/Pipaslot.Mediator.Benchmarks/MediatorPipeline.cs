using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Benchmarks.Actions;
using Pipaslot.Mediator.Middlewares;

namespace Pipaslot.Mediator.Benchmarks;

/// <summary>
/// Measure the pipeline shape cost in-process: custom middlewares in front of the handler and a nested call
/// (a handler calling the mediator again), which adds the notification propagation of the nested context.
/// </summary>
/// <remarks>
/// All scenarios run with the context accessor registered, as nested calls need it. <see cref="MediatorCore"/>
/// covers the bare call variants.
/// </remarks>
[MemoryDiagnoser]
public class MediatorPipeline
{
    private IMediator _mediator = null!;
    private readonly RequestAction _request = new("Hello World");
    private readonly MiddlewareRequest _middlewareRequest = new("Hello World");
    private readonly NestedAction _nestedRequest = new("Hello World");

    [GlobalSetup]
    public void GlobalSetup()
    {
        var services = new ServiceCollection();
        services.AddMediator()
            .AddActions([typeof(RequestAction), typeof(MiddlewareRequest), typeof(NestedAction)])
            .AddHandlers([typeof(RequestActionHandler), typeof(MiddlewareRequestHandler), typeof(NestedActionHandler)])
            .UseWhenAction<MiddlewareRequest>(m => m
                .Use<PassThroughMiddleware1>()
                .Use<PassThroughMiddleware2>()
                .Use<PassThroughMiddleware3>());

        _mediator = services.BuildServiceProvider().GetRequiredService<IMediator>();
    }

    [Benchmark(Baseline = true)]
    public Task Request()
    {
        return _mediator.ExecuteUnhandled(_request);
    }

    [Benchmark]
    public Task RequestWith3Middlewares()
    {
        return _mediator.ExecuteUnhandled(_middlewareRequest);
    }

    [Benchmark]
    public Task NestedRequest()
    {
        return _mediator.ExecuteUnhandled(_nestedRequest);
    }

    private record MiddlewareRequest(string Message) : IMediatorAction<string>;

    private class MiddlewareRequestHandler : IMediatorHandler<MiddlewareRequest, string>
    {
        public Task<string> Handle(MiddlewareRequest action, CancellationToken cancellationToken) => Task.FromResult(action.Message);
    }

    private record NestedAction(string Message) : IMediatorAction<string>;

    private class NestedActionHandler(IMediator mediator) : IMediatorHandler<NestedAction, string>
    {
        public async Task<string> Handle(NestedAction action, CancellationToken cancellationToken)
        {
            var result = await mediator.ExecuteUnhandled(new RequestAction(action.Message), cancellationToken);
            return result.Message;
        }
    }

    private class PassThroughMiddleware1 : IMediatorMiddleware
    {
        public Task Invoke(MediatorContext context, MiddlewareDelegate next) => next(context);
    }

    private class PassThroughMiddleware2 : IMediatorMiddleware
    {
        public Task Invoke(MediatorContext context, MiddlewareDelegate next) => next(context);
    }

    private class PassThroughMiddleware3 : IMediatorMiddleware
    {
        public Task Invoke(MediatorContext context, MiddlewareDelegate next) => next(context);
    }
}
