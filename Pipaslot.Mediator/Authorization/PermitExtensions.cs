using Pipaslot.Mediator.Authorization.Formatting;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Evaluates rules into a <see cref="Permit"/> on the server.
/// </summary>
public static class PermitExtensions
{
    /// <summary>
    /// Reduces the rules the same way the authorization pipeline does and formats the reason with the formatter.
    /// Inject <see cref="INodeFormatter"/>, so that the reason matches the message of a refused action.
    /// </summary>
    public static Permit ToPermit(this INodeFormatter formatter, RuleSet rules)
    {
        var node = rules.Reduce();
        return new Permit(Permit.ToStatus(node.Outcome), formatter.Format(node));
    }

    /// <summary>
    /// Resolves any policy (e.g. one combining <see cref="IdentityPolicy"/> with rules) and evaluates it like
    /// <see cref="ToPermit(INodeFormatter, RuleSet)"/>.
    /// </summary>
    public static async Task<Permit> ToPermit(this INodeFormatter formatter, IPolicy policy, IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        var rules = await policy.Resolve(services, cancellationToken).ConfigureAwait(false);
        return formatter.ToPermit(rules);
    }
}
