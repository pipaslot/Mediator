using Pipaslot.Mediator.Authorization.Formatting;
using System;
using System.Text.Json.Serialization;

namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Already evaluated answer to "can the current user do this?", made to be sent to the UI as a property of a result DTO
/// and bound to a button: <see cref="IsAvailable"/> decides whether the element is rendered,
/// <see cref="IsEnabled"/> whether it can be used and <see cref="Reason"/> explains why not (e.g. as a tooltip).
/// </summary>
/// <remarks>
/// <para>
/// A permit is only the result. Compose the rules as usual with <see cref="Rule"/>, <see cref="RuleSet"/> or any <see cref="IPolicy"/>,
/// and evaluate them on the server with <see cref="PermitExtensions.ToPermit(RuleSet, INodeFormatter?)"/> or
/// <see cref="PermitExtensions.ToPermit(IPolicy, IServiceProvider, System.Threading.CancellationToken)"/>: the outcome is reduced
/// the same way the pipeline does it, and the reason is produced by an <see cref="INodeFormatter"/>.
/// Return the same rules from <see cref="IHandlerAuthorization{TAction}"/> of the action handler, so that the button and
/// the handler share one definition. A permit in the UI is only a hint, the pipeline enforces the policy.
/// </para>
/// <para>
/// Use it when a query returns data together with what the user can do with them, e.g. a detail with several buttons:
/// the permits come in the same call as the data, so the UI needs no extra round trip per button.
/// For a single action without any data loaded upfront (e.g. a create button), call
/// <see cref="MediatorExtensions.Authorize"/> instead and convert its result with <see cref="AuthorizeRequestResponse.ToPermit"/>.
/// </para>
/// <para>
/// It is a value type, so <c>default(Permit)</c> is <see cref="AccessType.Unavailable"/> with an empty reason:
/// a DTO property that the handler forgets to set hides the element instead of enabling it.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Server, in the query handler. TicketRules.Assign returns a RuleSet, the same one the command handler returns from Authorize.
/// dto.CanAssign = TicketRules.Assign(ticket, user).ToPermit();
///
/// // Razor
/// @if (dto.CanAssign.IsAvailable)
/// {
///     &lt;button disabled="@dto.CanAssign.IsDisabled" title="@dto.CanAssign.Reason"&gt;Assign&lt;/button&gt;
/// }
/// </code>
/// </example>
public readonly record struct Permit
{
    // Null stands for Unavailable, so that default(Permit) and an explicitly unavailable permit are the same value
    private readonly AccessType? _access;

    /// <summary>
    /// Creates a permit with the given access and reason. On the server, prefer <see cref="PermitExtensions.ToPermit(RuleSet, INodeFormatter?)"/>,
    /// which evaluates rules and formats the reason.
    /// </summary>
    public Permit(AccessType access, string? reason = null)
    {
        Access = access;
        Reason = reason!;
    }

    /// <summary>
    /// Result of the evaluation. <see cref="AccessType.Unavailable"/> for <c>default(Permit)</c>.
    /// </summary>
    public AccessType Access
    {
        get => _access ?? AccessType.Unavailable;
        init => _access = value == AccessType.Unavailable ? null : value;
    }

    /// <summary>
    /// Explanation displayed to the user, typically why the action is disabled. Never null, empty when there is no reason.
    /// </summary>
    public string Reason
    {
        get => field ?? string.Empty;
        init => field = string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>
    /// The element is rendered. It still can be disabled, see <see cref="IsEnabled"/>.
    /// </summary>
    [JsonIgnore]
    public bool IsAvailable => Access != AccessType.Unavailable;

    /// <summary>
    /// The element is not rendered at all.
    /// </summary>
    [JsonIgnore]
    public bool IsUnavailable => Access == AccessType.Unavailable;

    /// <summary>
    /// The element is rendered and the user can use it.
    /// </summary>
    [JsonIgnore]
    public bool IsEnabled => Access == AccessType.Allow;

    /// <summary>
    /// The user can not use the element, either because it is denied or unavailable. Opposite of <see cref="IsEnabled"/>,
    /// meant for the <c>disabled</c> HTML attribute.
    /// </summary>
    [JsonIgnore]
    public bool IsDisabled => Access != AccessType.Allow;

    /// <summary>
    /// Turns a denied permit into an unavailable one, for places that hide an element instead of disabling it.
    /// </summary>
    public Permit HideWhenDisabled() => Access == AccessType.Deny ? this with { Access = AccessType.Unavailable } : this;

    /// <summary>
    /// Turns an unavailable permit into a denied one, for places that keep every element rendered, e.g. a toolbar with a fixed layout.
    /// </summary>
    public Permit ShowWhenUnavailable() => Access == AccessType.Unavailable ? this with { Access = AccessType.Deny } : this;
}
