using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Contracts.Identity;

/// <summary>
/// Marks an action that only another action of the server may call: it is allowed as a nested call from a handler, and
/// denied as a root call, whether it comes over HTTP or from a component running on the server.
/// </summary>
/// <remarks>
/// The rule is part of the action, so it holds without any registration in the pipeline. The parent action is authorized
/// by its own policy, the nested call inherits its user and adds no identity rule. Requires the context accessor on the
/// server (enabled by default in <c>AddMediatorServer</c>), without it every call counts as a root call and is denied.
/// </remarks>
[AttributeUsage(AttributeTargets.Class)]
public sealed class InternalPolicyAttribute : Attribute, IPolicy
{
    public const string DenyReason = "The action can be called only by another action of the server.";

    public Task<RuleSet> Resolve(IServiceProvider services, CancellationToken cancellationToken)
    {
        var context = services.GetService<IMediatorContextAccessor>()?.Context;
        return Rule.AllowOrDeny(context?.IsNested == true, denyReason: DenyReason).Resolve(services, cancellationToken);
    }
}
