using System.Threading.Tasks;

namespace Pipaslot.Mediator.Analyzers.Tests;

using VerifyCS = CSharpAnalyzerVerifier<UnguardedUnhandledCallAnalyzer>;

/// <summary>
/// Covers <see cref="UnguardedUnhandledCallAnalyzer"/>: it must report <c>DispatchUnhandled</c>/<c>ExecuteUnhandled</c>
/// outside the <c>try</c> block of a <c>try</c>/<c>catch</c> in a Blazor component (PIPMED006) and in a hosted service
/// member called by the host (PIPMED007). It must not report a call guarded by any catch clause, <c>Dispatch</c>/
/// <c>Execute</c> (which never throw on failure, see <see cref="IgnoredMediatorResponseAnalyzerTests"/>), a hosted
/// service helper method, or a class that is neither. The Blazor and hosting types are stubbed in the source, the rule
/// resolves them by metadata name only.
/// </summary>
public class UnguardedUnhandledCallAnalyzerTests
{
    private const string Preamble = """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using Pipaslot.Mediator;

        namespace Microsoft.AspNetCore.Components
        {
            public interface IComponent { }
            public abstract class ComponentBase : IComponent { }
        }

        namespace Microsoft.Extensions.Hosting
        {
            public interface IHostedService
            {
                Task StartAsync(CancellationToken cancellationToken);
                Task StopAsync(CancellationToken cancellationToken);
            }

            public abstract class BackgroundService : IHostedService
            {
                protected abstract Task ExecuteAsync(CancellationToken stoppingToken);
                public virtual Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
                public virtual Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            }
        }

        public class SomeMessage : IMessage { }

        public class SomeRequest : IRequest<int> { }

        """;

    [Fact]
    public async Task DispatchUnhandled_InComponentWithoutTry_ReportsPipmed006()
    {
        var source = Preamble + """
            public class Page : Microsoft.AspNetCore.Components.ComponentBase
            {
                private IMediator Mediator { get; set; } = null!;

                private async Task OnClick()
                {
                    await {|#0:Mediator.DispatchUnhandled(new SomeMessage())|};
                }
            }
            """;
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnguardedUnhandledCallInComponentId)
            .WithLocation(0)
            .WithArguments("DispatchUnhandled", "Page", "Dispatch");

        await VerifyCS.VerifyAnalyzerAsync(source, expected);
    }

    [Fact]
    public async Task ExecuteUnhandled_InComponentLambdaWithoutTry_ReportsPipmed006()
    {
        var source = Preamble + """
            public class Page : Microsoft.AspNetCore.Components.ComponentBase
            {
                private IMediator Mediator { get; set; } = null!;

                private Func<Task<int>> Load => () => {|#0:Mediator.ExecuteUnhandled(new SomeRequest())|};
            }
            """;
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnguardedUnhandledCallInComponentId)
            .WithLocation(0)
            .WithArguments("ExecuteUnhandled", "Page", "Execute");

        await VerifyCS.VerifyAnalyzerAsync(source, expected);
    }

    [Fact]
    public async Task DispatchUnhandled_InCatchBlockOfComponent_ReportsPipmed006()
    {
        var source = Preamble + """
            public class Page : Microsoft.AspNetCore.Components.ComponentBase
            {
                private IMediator Mediator { get; set; } = null!;

                private async Task OnClick()
                {
                    try
                    {
                    }
                    catch (Exception)
                    {
                        await {|#0:Mediator.DispatchUnhandled(new SomeMessage())|};
                    }
                }
            }
            """;
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnguardedUnhandledCallInComponentId)
            .WithLocation(0)
            .WithArguments("DispatchUnhandled", "Page", "Dispatch");

        await VerifyCS.VerifyAnalyzerAsync(source, expected);
    }

    [Fact]
    public async Task DispatchUnhandled_InComponentTryFinallyWithoutCatch_ReportsPipmed006()
    {
        var source = Preamble + """
            public class Page : Microsoft.AspNetCore.Components.ComponentBase
            {
                private IMediator Mediator { get; set; } = null!;

                private async Task OnClick()
                {
                    try
                    {
                        await {|#0:Mediator.DispatchUnhandled(new SomeMessage())|};
                    }
                    finally
                    {
                    }
                }
            }
            """;
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnguardedUnhandledCallInComponentId)
            .WithLocation(0)
            .WithArguments("DispatchUnhandled", "Page", "Dispatch");

        await VerifyCS.VerifyAnalyzerAsync(source, expected);
    }

    [Fact]
    public async Task DispatchUnhandled_InComponentNestedInsideTryWithCatch_NoDiagnostic()
    {
        var source = Preamble + """
            public class Page : Microsoft.AspNetCore.Components.ComponentBase
            {
                private IMediator Mediator { get; set; } = null!;

                private async Task OnClick(bool flag)
                {
                    try
                    {
                        if (flag)
                        {
                            await Mediator.DispatchUnhandled(new SomeMessage());
                        }
                    }
                    catch (InvalidOperationException)
                    {
                    }
                }
            }
            """;

        await VerifyCS.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task Dispatch_InComponentWithoutTry_NoDiagnostic()
    {
        var source = Preamble + """
            public class Page : Microsoft.AspNetCore.Components.ComponentBase
            {
                private IMediator Mediator { get; set; } = null!;

                private async Task OnClick()
                {
                    var response = await Mediator.Dispatch(new SomeMessage());
                }
            }
            """;

        await VerifyCS.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task DispatchUnhandled_InOrdinaryClassWithoutTry_NoDiagnostic()
    {
        var source = Preamble + """
            public class Service(IMediator mediator)
            {
                public Task Run() => mediator.DispatchUnhandled(new SomeMessage());
            }
            """;

        await VerifyCS.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task DispatchUnhandled_InBackgroundServiceExecuteAsyncWithoutTry_ReportsPipmed007()
    {
        var source = Preamble + """
            public class Worker(IMediator mediator) : Microsoft.Extensions.Hosting.BackgroundService
            {
                protected override async Task ExecuteAsync(CancellationToken stoppingToken)
                {
                    await {|#0:mediator.DispatchUnhandled(new SomeMessage(), stoppingToken)|};
                }
            }
            """;
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnguardedUnhandledCallInHostedServiceId)
            .WithLocation(0)
            .WithArguments("DispatchUnhandled", "Worker", "Dispatch");

        await VerifyCS.VerifyAnalyzerAsync(source, expected);
    }

    [Fact]
    public async Task ExecuteUnhandled_InHostedServiceStartAsyncWithoutTry_ReportsPipmed007()
    {
        var source = Preamble + """
            public class Warmup(IMediator mediator) : Microsoft.Extensions.Hosting.IHostedService
            {
                public async Task StartAsync(CancellationToken cancellationToken)
                {
                    await {|#0:mediator.ExecuteUnhandled(new SomeRequest(), cancellationToken)|};
                }

                public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            }
            """;
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnguardedUnhandledCallInHostedServiceId)
            .WithLocation(0)
            .WithArguments("ExecuteUnhandled", "Warmup", "Execute");

        await VerifyCS.VerifyAnalyzerAsync(source, expected);
    }

    [Fact]
    public async Task DispatchUnhandled_InBackgroundServiceLoopWithCatch_NoDiagnostic()
    {
        var source = Preamble + """
            public class Worker(IMediator mediator) : Microsoft.Extensions.Hosting.BackgroundService
            {
                protected override async Task ExecuteAsync(CancellationToken stoppingToken)
                {
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        try
                        {
                            await mediator.DispatchUnhandled(new SomeMessage(), stoppingToken);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
            }
            """;

        await VerifyCS.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task DispatchUnhandled_InBackgroundServiceHelperMethod_NoDiagnostic()
    {
        var source = Preamble + """
            public class Worker(IMediator mediator) : Microsoft.Extensions.Hosting.BackgroundService
            {
                protected override async Task ExecuteAsync(CancellationToken stoppingToken)
                {
                    try
                    {
                        await RunOnce(stoppingToken);
                    }
                    catch (Exception)
                    {
                    }
                }

                private Task RunOnce(CancellationToken cancellationToken)
                    => mediator.DispatchUnhandled(new SomeMessage(), cancellationToken);
            }
            """;

        await VerifyCS.VerifyAnalyzerAsync(source);
    }
}
