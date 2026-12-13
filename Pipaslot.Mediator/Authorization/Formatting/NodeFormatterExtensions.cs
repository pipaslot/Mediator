using System.Linq;

namespace Pipaslot.Mediator.Authorization.Formatting;

/// <summary>
/// Turns rules into the user-facing answer, the single place where a <see cref="RuleSet"/> becomes an <see cref="AuthorizeRequestResponse"/>.
/// </summary>
public static class NodeFormatterExtensions
{
    /// <summary>
    /// Reduces the rules the same way the authorization pipeline does and formats the reason with <see cref="INodeFormatter.FormatReason"/>,
    /// i.e. without the introductory text used in exception messages. The same evaluation as <see cref="MediatorExtensions.Authorize"/>,
    /// without a call to the server.
    /// </summary>
    /// <remarks>
    /// Meant for rules sent to the UI as a property of a result DTO (e.g. <c>RuleSet CanAssign</c> of a detail), so that a page with
    /// several buttons gets all of them in the same call as its data, and the handler of the action returns the same rules from its
    /// authorization. Inject <see cref="INodeFormatter"/> in the component: the client then formats the reason with its own formatter.
    /// A null <paramref name="rules"/> (a property the handler did not set) evaluates to <see cref="AccessType.Unavailable"/>,
    /// so an element bound to it stays hidden. The serialized rules expose their whole structure to the client; when that is
    /// not acceptable, evaluate them already on the server and send only the result.
    /// </remarks>
    public static AuthorizeRequestResponse Evaluate(this INodeFormatter formatter, RuleSet? rules)
    {
        return Evaluate(formatter, rules, withPrefix: false);
    }

    internal static AuthorizeRequestResponse Evaluate(INodeFormatter formatter, RuleSet? rules, bool withPrefix)
    {
        if (rules is null)
        {
            return new AuthorizeRequestResponse { Access = AccessType.Unavailable };
        }

        var rootNode = rules.Reduce();
        return new AuthorizeRequestResponse
        {
            Access = rootNode.Outcome.ToAccessType(),
            Reason = withPrefix ? formatter.Format(rootNode) : formatter.FormatReason(rootNode),
            IsIdentityStatic = rules.RulesRecursive.All(r => r.Scope == RuleScope.Identity)
        };
    }
}
