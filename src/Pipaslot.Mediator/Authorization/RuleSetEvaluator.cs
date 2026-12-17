using Pipaslot.Mediator.Authorization.Formatting;
using System.Linq;

namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Default <see cref="IRuleSetEvaluator"/>: reduces the rules as the authorization pipeline does and formats the reason with
/// <paramref name="formatter"/>. Construct it directly where no container is available, e.g. in a unit test.
/// </summary>
/// <param name="formatter">Formats the reason; the one registered in the container when resolved from it.</param>
public class RuleSetEvaluator(INodeFormatter formatter) : IRuleSetEvaluator
{
    /// <summary>
    /// Reduces <paramref name="rules"/> to its outcome and formats the reason with <see cref="INodeFormatter.FormatReason"/>.
    /// A null <paramref name="rules"/> evaluates to <see cref="AccessType.Unavailable"/>.
    /// </summary>
    public AuthorizeRequestResponse Evaluate(RuleSet? rules) => Evaluate(formatter, rules);

    internal static AuthorizeRequestResponse Evaluate(INodeFormatter formatter, RuleSet? rules)
    {
        if (rules is null)
        {
            return new AuthorizeRequestResponse { Access = AccessType.Unavailable };
        }

        var rootNode = rules.Reduce();
        return new AuthorizeRequestResponse
        {
            Access = rootNode.Outcome.ToAccessType(),
            Reason = formatter.FormatReason(rootNode),
            IsIdentityStatic = rules.RulesRecursive.All(r => r.Scope == RuleScope.Identity)
        };
    }
}
