using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Pipaslot.Mediator.Analyzers;

/// <summary>
/// Flags a call to <c>IMediator.DispatchUnhandled</c>/<c>IMediator.ExecuteUnhandled&lt;TResult&gt;</c> that is not
/// inside the <c>try</c> block of a <c>try</c> statement with at least one <c>catch</c> clause, in the two places where
/// nothing else catches the exception it throws: a Blazor component (<c>PIPMED006</c>) and a member of a hosted service
/// that the host calls directly (<c>PIPMED007</c>). Each place has its own ID so that a consumer can disable one of them
/// only - typically <c>PIPMED006</c> for an application relying on an <c>ErrorBoundary</c>, which this rule cannot see
/// because it is part of the runtime component tree.
/// Everywhere else (handlers, controllers, minimal API endpoints, ordinary services) a thrown exception is the intended
/// behavior of these methods and reaches a boundary that handles it, so it is not reported.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnguardedUnhandledCallAnalyzer : DiagnosticAnalyzer
{
    private const string DispatchUnhandledMethodName = "DispatchUnhandled";
    private const string ExecuteUnhandledMethodName = "ExecuteUnhandled";
    private const string ComponentMetadataName = "Microsoft.AspNetCore.Components.IComponent";
    private const string HostedServiceMetadataName = "Microsoft.Extensions.Hosting.IHostedService";
    private const string HostedLifecycleServiceMetadataName = "Microsoft.Extensions.Hosting.IHostedLifecycleService";
    private const string BackgroundServiceMetadataName = "Microsoft.Extensions.Hosting.BackgroundService";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(
            DiagnosticDescriptors.UnguardedUnhandledCallInComponent,
            DiagnosticDescriptors.UnguardedUnhandledCallInHostedService);

    public override void Initialize(AnalysisContext context)
    {
        // Razor components compile into source-generated code, so generated code has to be analyzed too, otherwise
        // every @code block and markup event handler is skipped. The #line mapping reports into the .razor file.
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var compilation = compilationContext.Compilation;
            var mediatorInterface = compilation.GetTypeByMetadataName(IgnoredMediatorResponseAnalyzer.MediatorMetadataName);
            if (mediatorInterface is null)
            {
                return;
            }

            var dispatchUnhandled = mediatorInterface.GetMembers(DispatchUnhandledMethodName).OfType<IMethodSymbol>().SingleOrDefault();
            var executeUnhandled = mediatorInterface.GetMembers(ExecuteUnhandledMethodName).OfType<IMethodSymbol>().SingleOrDefault();
            var symbols = new Symbols(
                compilation.GetTypeByMetadataName(ComponentMetadataName),
                compilation.GetTypeByMetadataName(HostedServiceMetadataName),
                compilation.GetTypeByMetadataName(HostedLifecycleServiceMetadataName),
                compilation.GetTypeByMetadataName(BackgroundServiceMetadataName));
            if (dispatchUnhandled is null || executeUnhandled is null
                || (symbols.Component is null && symbols.HostedService is null))
            {
                // Neither Blazor nor hosting is referenced - there is no place where this rule could report.
                return;
            }

            compilationContext.RegisterOperationAction(
                operationContext => AnalyzeInvocation(operationContext, dispatchUnhandled, executeUnhandled, symbols),
                OperationKind.Invocation);
        });
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        IMethodSymbol dispatchUnhandled,
        IMethodSymbol executeUnhandled,
        Symbols symbols)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;

        string? replacement;
        if (IsMediatorMethod(method, dispatchUnhandled))
        {
            replacement = IgnoredMediatorResponseAnalyzer.DispatchMethodName;
        }
        else if (IsMediatorMethod(method, executeUnhandled))
        {
            replacement = IgnoredMediatorResponseAnalyzer.ExecuteMethodName;
        }
        else
        {
            return;
        }

        var containingType = context.ContainingSymbol.ContainingType;
        if (containingType is null)
        {
            return;
        }

        DiagnosticDescriptor descriptor;
        if (symbols.Component is not null && Implements(containingType, symbols.Component))
        {
            descriptor = DiagnosticDescriptors.UnguardedUnhandledCallInComponent;
        }
        else if (IsHostCalledMember(context.ContainingSymbol, symbols))
        {
            descriptor = DiagnosticDescriptors.UnguardedUnhandledCallInHostedService;
        }
        else
        {
            return;
        }

        if (IsInsideTryWithCatch(invocation.Syntax))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            descriptor,
            invocation.Syntax.GetLocation(),
            method.Name,
            containingType.Name,
            replacement));
    }

    /// <summary>
    /// True when <paramref name="node"/> lies in the <c>try</c> block of a <c>try</c> statement with at least one
    /// <c>catch</c> clause, at any depth. Deliberately over-suppresses: whatever the catch clause catches, and even when
    /// the call is in a lambda that runs after the <c>try</c> statement has completed, the developer has shown that the
    /// failure is being thought about, which is all this rule asks for.
    /// </summary>
    private static bool IsInsideTryWithCatch(SyntaxNode node)
    {
        var child = node;
        for (var parent = node.Parent; parent is not null; child = parent, parent = parent.Parent)
        {
            if (parent is TryStatementSyntax tryStatement
                && tryStatement.Catches.Count > 0
                && child == tryStatement.Block)
            {
                return true;
            }

            if (parent is MemberDeclarationSyntax)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// True when <paramref name="member"/> is a method the host invokes itself: an override of
    /// <c>BackgroundService.ExecuteAsync</c>/<c>StartAsync</c>/<c>StopAsync</c>, or an implementation of an
    /// <c>IHostedService</c>/<c>IHostedLifecycleService</c> member. Helper methods called from those are not checked,
    /// because their caller may already guard them.
    /// </summary>
    private static bool IsHostCalledMember(ISymbol member, Symbols symbols)
    {
        if (member is not IMethodSymbol method || symbols.HostedService is null)
        {
            return false;
        }

        for (var overridden = method.OverriddenMethod; overridden is not null; overridden = overridden.OverriddenMethod)
        {
            if (symbols.BackgroundService is not null
                && SymbolEqualityComparer.Default.Equals(overridden.ContainingType, symbols.BackgroundService))
            {
                return true;
            }
        }

        return ImplementsInterfaceMember(method, symbols.HostedService)
               || (symbols.HostedLifecycleService is not null && ImplementsInterfaceMember(method, symbols.HostedLifecycleService));
    }

    private static bool ImplementsInterfaceMember(IMethodSymbol method, INamedTypeSymbol interfaceType)
    {
        if (!Implements(method.ContainingType, interfaceType))
        {
            return false;
        }

        foreach (var interfaceMember in interfaceType.GetMembers().OfType<IMethodSymbol>())
        {
            var implementation = method.ContainingType.FindImplementationForInterfaceMember(interfaceMember);
            if (SymbolEqualityComparer.Default.Equals(implementation, method))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol interfaceType)
        => type.AllInterfaces.Contains(interfaceType, SymbolEqualityComparer.Default);

    /// <summary>
    /// True when <paramref name="method"/> is <paramref name="mediatorMethod"/> itself or its implementation on a type
    /// implementing <c>IMediator</c>.
    /// </summary>
    private static bool IsMediatorMethod(IMethodSymbol method, IMethodSymbol mediatorMethod)
    {
        if (SymbolEqualityComparer.Default.Equals(method.OriginalDefinition, mediatorMethod))
        {
            return true;
        }

        var implementation = method.ContainingType?.FindImplementationForInterfaceMember(mediatorMethod);
        return implementation is not null
               && SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, method.OriginalDefinition);
    }

    private sealed class Symbols(
        INamedTypeSymbol? component,
        INamedTypeSymbol? hostedService,
        INamedTypeSymbol? hostedLifecycleService,
        INamedTypeSymbol? backgroundService)
    {
        public INamedTypeSymbol? Component { get; } = component;
        public INamedTypeSymbol? HostedService { get; } = hostedService;
        public INamedTypeSymbol? HostedLifecycleService { get; } = hostedLifecycleService;
        public INamedTypeSymbol? BackgroundService { get; } = backgroundService;
    }
}
