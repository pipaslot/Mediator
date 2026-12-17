using System;

namespace Pipaslot.Mediator.Authorization.Formatting;

/// <summary>
/// Former entry point for evaluating rules in the UI, replaced by <see cref="IRuleSetEvaluator"/>.
/// </summary>
public static class NodeFormatterExtensions
{
    /// <summary>
    /// The same evaluation as <see cref="IRuleSetEvaluator.Evaluate"/> with <paramref name="formatter"/>.
    /// </summary>
    /// <remarks>
    /// Inject <see cref="IRuleSetEvaluator"/> instead of <see cref="INodeFormatter"/> in the component, or use
    /// <see cref="RuleSetExtensions.GetAccess"/> when the reason is not shown. The formatter stays the extension point for the wording.
    /// </remarks>
    [Obsolete("Inject IRuleSetEvaluator and call its Evaluate, or use RuleSet.GetAccess() when the reason is not needed.")]
    public static AuthorizeRequestResponse Evaluate(this INodeFormatter formatter, RuleSet? rules)
    {
        return RuleSetEvaluator.Evaluate(formatter, rules);
    }
}
