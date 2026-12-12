using Pipaslot.Mediator.Authorization.Formatting;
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
/// and evaluate them on the server with <see cref="PermitExtensions.ToPermit(INodeFormatter, RuleSet)"/>: the outcome is reduced
/// the same way the pipeline does it, and the reason is produced by the registered <see cref="INodeFormatter"/>.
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
/// It is a value type, so <c>default(Permit)</c> is <see cref="PermitStatus.Unavailable"/> with an empty reason:
/// a DTO property that the handler forgets to set hides the element instead of enabling it.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Server, in the query handler with INodeFormatter injected
/// dto.CanAssign = formatter.ToPermit(TicketRules.Assign(ticket, user));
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
    private readonly string? _reason;

    /// <summary>
    /// Creates a permit with the given status and reason. On the server, prefer <see cref="PermitExtensions.ToPermit(INodeFormatter, RuleSet)"/>,
    /// which evaluates rules and formats the reason.
    /// </summary>
    public Permit(PermitStatus status, string? reason = null)
    {
        Status = status;
        _reason = string.IsNullOrEmpty(reason) ? null : reason;
    }

    /// <summary>
    /// Result of the evaluation. <see cref="PermitStatus.Unavailable"/> for <c>default(Permit)</c>.
    /// </summary>
    public PermitStatus Status { get; init; }

    /// <summary>
    /// Explanation displayed to the user, typically why the action is disabled. Never null, empty when there is no reason.
    /// </summary>
    /// <remarks>An empty value is stored as null, so that a permit without a reason equals <c>default(Permit)</c> of the same status.</remarks>
    public string Reason
    {
        get => _reason ?? string.Empty;
        init => _reason = string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>
    /// The element is rendered. It still can be disabled, see <see cref="IsEnabled"/>.
    /// </summary>
    [JsonIgnore]
    public bool IsAvailable => Status != PermitStatus.Unavailable;

    /// <summary>
    /// The element is not rendered at all.
    /// </summary>
    [JsonIgnore]
    public bool IsUnavailable => Status == PermitStatus.Unavailable;

    /// <summary>
    /// The element is rendered and the user can use it.
    /// </summary>
    [JsonIgnore]
    public bool IsEnabled => Status == PermitStatus.Enabled;

    /// <summary>
    /// The user can not use the element, either because it is disabled or unavailable. Opposite of <see cref="IsEnabled"/>,
    /// meant for the <c>disabled</c> HTML attribute.
    /// </summary>
    [JsonIgnore]
    public bool IsDisabled => Status != PermitStatus.Enabled;

    /// <summary>
    /// Turns a disabled permit into an unavailable one, for places that hide an element instead of disabling it.
    /// </summary>
    public Permit HideWhenDisabled() => Status == PermitStatus.Disabled ? this with { Status = PermitStatus.Unavailable } : this;

    /// <summary>
    /// Turns an unavailable permit into a disabled one, for places that keep every element rendered, e.g. a toolbar with a fixed layout.
    /// </summary>
    public Permit ShowWhenUnavailable() => Status == PermitStatus.Unavailable ? this with { Status = PermitStatus.Disabled } : this;

    internal static PermitStatus ToStatus(RuleOutcome outcome) => outcome.ToAccessType() switch
    {
        AccessType.Allow => PermitStatus.Enabled,
        AccessType.Deny => PermitStatus.Disabled,
        _ => PermitStatus.Unavailable
    };
}
