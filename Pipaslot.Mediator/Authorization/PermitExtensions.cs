using Microsoft.Extensions.DependencyInjection;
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
    private static readonly DefaultNodeFormatter DefaultFormatter = new();

    /// <summary>
    /// Reduces the rules the same way the authorization pipeline does and formats the reason.
    /// </summary>
    /// <param name="rules">Rules of the action, ideally the same instance the handler returns from its authorization.</param>
    /// <param name="formatter">
    /// Formatter of the reason. When null, <see cref="DefaultNodeFormatter"/> is used, which ignores a formatter registered
    /// by <c>UseNodeFormatter</c>. Pass the injected one, or use <see cref="ToPermit(IPolicy, IServiceProvider, CancellationToken)"/>,
    /// when the reason must match the message of a refused action.
    /// </param>
    public static Permit ToPermit(this RuleSet rules, INodeFormatter? formatter = null)
    {
        var node = rules.Reduce();
        return new Permit(node.Outcome.ToAccessType(), (formatter ?? DefaultFormatter).Format(node));
    }

    /// <summary>
    /// Evaluates a single rule, see <see cref="ToPermit(RuleSet, INodeFormatter?)"/>.
    /// </summary>
    public static Permit ToPermit(this Rule rule, INodeFormatter? formatter = null) => new RuleSet(rule).ToPermit(formatter);

    /// <summary>
    /// Resolves any policy (e.g. one combining <see cref="IdentityPolicy"/> with rules) and evaluates it with the
    /// <see cref="INodeFormatter"/> registered in <paramref name="services"/>, so the reason matches the message of a refused action.
    /// </summary>
    public static async Task<Permit> ToPermit(this IPolicy policy, IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var rules = await policy.Resolve(services, cancellationToken).ConfigureAwait(false);
        return rules.ToPermit(services.GetService<INodeFormatter>());
    }
}
