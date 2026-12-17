using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Authorization.Formatting;

namespace Pipaslot.Mediator.Tests;

/// <summary>
/// <see cref="IRuleSetEvaluator"/> registered by <c>AddMediator</c> formats the reason with whichever <see cref="INodeFormatter"/>
/// the container resolves, so replacing the formatter is enough to change the wording in the UI. The evaluation itself is covered by
/// <see cref="Authorization.RuleSetEvaluatorTests"/>.
/// </summary>
public class ServiceCollectionExtensions_RuleSetEvaluatorTests
{
    [Fact]
    public void ReplaceNodeFormatter_ResolvedEvaluator_FormatsWithReplacedFormatter()
    {
        var services = new ServiceCollection();
        services.AddMediator();
        services.ReplaceNodeFormatter<FixedFormatter>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var evaluator = scope.ServiceProvider.GetRequiredService<IRuleSetEvaluator>();

        var result = evaluator.Evaluate(Rule.Deny("Denied."));

        Assert.Equal("Fixed", result.Reason);
    }

    private class FixedFormatter : INodeFormatter
    {
        public string Format(IRecursiveNode rootNode) => "Fixed";
    }
}
