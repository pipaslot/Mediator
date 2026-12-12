using System;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Already evaluated answer to "can the current user do this?", made to be sent to the UI as a property of a result DTO
/// and bound to a button: <see cref="IsAvailable"/> decides whether the element is rendered,
/// <see cref="IsEnabled"/> whether it can be used and <see cref="Reason"/> explains why not (e.g. as a tooltip).
/// </summary>
/// <remarks>
/// <para>
/// Use it when a query returns data together with what the user can do with them, e.g. a detail with ten buttons:
/// the permits are computed on the server in the same call as the data, so the UI needs no extra round trip per button.
/// For a single action without any data loaded upfront (e.g. a create button), call
/// <see cref="MediatorExtensions.Authorize"/> instead and convert its result with <see cref="AuthorizeRequestResponse.ToPermit"/>.
/// </para>
/// <para>
/// Unlike <see cref="Rule"/> and <see cref="RuleSet"/>, which keep the whole tree of rules for the formatter, a permit is
/// flat: a status and one reason. It is a value type, so <c>default(Permit)</c> is <see cref="PermitStatus.Unavailable"/>
/// with an empty reason, and a DTO property that the handler forgets to set hides the element instead of enabling it.
/// </para>
/// <para>
/// A permit sent to the UI is only a hint. The server must still enforce it: return the same permit from
/// <see cref="IHandlerAuthorization{TAction}"/> of the action handler (a permit is an <see cref="IPolicy"/>), so that
/// the button and the handler share one definition of the rule.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Server, in the query handler
/// dto.CanAssign = Permit.EnabledOrUnavailable(ticket.AssignedTo is null, "The ticket is already assigned.")
///               &amp; Permit.EnabledOrDisabled(user.IsStaff(), "Only agents can assign tickets.");
///
/// // Razor
/// @if (dto.CanAssign.IsAvailable)
/// {
///     &lt;button disabled="@dto.CanAssign.IsDisabled" title="@dto.CanAssign.Reason"&gt;Assign&lt;/button&gt;
/// }
/// </code>
/// </example>
public readonly struct Permit : IPolicy, IEquatable<Permit>
{
    private const string ReasonSeparator = " ";

    private readonly string? _reason;

    /// <summary>
    /// Shared result of the evaluation. <see cref="PermitStatus.Unavailable"/> for <c>default(Permit)</c>.
    /// </summary>
    /// <remarks>Has an <c>init</c> accessor only for serializers configured to skip read-only properties.</remarks>
    public PermitStatus Status { get; init; }

    /// <summary>
    /// Explanation displayed to the user, typically why the action is disabled. Can also carry a warning for an enabled action.
    /// Never null, empty when no reason was given.
    /// </summary>
    /// <remarks>Has an <c>init</c> accessor only for serializers configured to skip read-only properties.</remarks>
    public string Reason
    {
        get => _reason ?? string.Empty;
        init => _reason = value;
    }

    /// <summary>
    /// Creates a permit with the given status and reason. Prefer the factory methods, e.g. <see cref="EnabledOrDisabled"/>.
    /// </summary>
    [JsonConstructor]
    public Permit(PermitStatus status, string? reason)
    {
        Status = status;
        _reason = reason;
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
    /// The user can not use the element, either because it is disabled or unavailable. Opposite of <see cref="IsEnabled"/>, meant for the <c>disabled</c> HTML attribute.
    /// </summary>
    [JsonIgnore]
    public bool IsDisabled => Status != PermitStatus.Enabled;

    /// <summary>
    /// The user can see and use the element. The reason can carry a warning shown even when the action is allowed.
    /// </summary>
    public static Permit Enabled(string reason = "") => new(PermitStatus.Enabled, reason);

    /// <summary>
    /// The user can see the element but can not use it. The reason should explain why.
    /// </summary>
    public static Permit Disabled(string reason = "") => new(PermitStatus.Disabled, reason);

    /// <summary>
    /// The element is hidden, e.g. the action makes no sense in the current state of the data. Same as <c>default(Permit)</c> with a reason.
    /// </summary>
    public static Permit Unavailable(string reason = "") => new(PermitStatus.Unavailable, reason);

    /// <summary>
    /// <see cref="Enabled"/> when the condition is met, otherwise <see cref="Disabled"/> with the reason.
    /// </summary>
    public static Permit EnabledOrDisabled(bool condition, string disabledReason = "")
        => condition ? Enabled() : Disabled(disabledReason);

    /// <summary>
    /// <see cref="Enabled"/> when the condition is met, otherwise <see cref="Unavailable"/> with the reason.
    /// </summary>
    public static Permit EnabledOrUnavailable(bool condition, string unavailableReason = "")
        => condition ? Enabled() : Unavailable(unavailableReason);

    /// <summary>
    /// Turns a disabled permit into an unavailable one, for places that hide an element instead of disabling it.
    /// </summary>
    public Permit HideWhenDisabled() => Status == PermitStatus.Disabled ? Unavailable(Reason) : this;

    /// <summary>
    /// Turns an unavailable permit into a disabled one, for places that must keep the element rendered.
    /// </summary>
    public Permit ShowWhenUnavailable() => Status == PermitStatus.Unavailable ? Disabled(Reason) : this;

    /// <summary>
    /// Throws <see cref="AuthorizationRuleNotMetException"/> unless the permit is enabled.
    /// For a handler, prefer returning the permit from <see cref="IHandlerAuthorization{TAction}"/>, which the pipeline enforces before the handler runs.
    /// </summary>
    public void ThrowIfDisabled()
    {
        if (!IsEnabled)
        {
            throw new AuthorizationRuleNotMetException(new RuleSet(ToRule()), Reason);
        }
    }

    /// <summary>
    /// Converts the permit to a <see cref="Rule"/>: Enabled to <see cref="RuleOutcome.Allow"/>, Disabled to <see cref="RuleOutcome.Deny"/>
    /// and Unavailable to <see cref="RuleOutcome.Unavailable"/>.
    /// </summary>
    public Rule ToRule() => Status switch
    {
        PermitStatus.Enabled => Rule.Allow(Reason),
        PermitStatus.Disabled => Rule.Deny(Reason),
        _ => Rule.Unavailable(Reason)
    };

    /// <summary>
    /// Resolves to a <see cref="RuleSet"/> with the single rule from <see cref="ToRule"/>, so that an unavailable or disabled permit denies the action.
    /// </summary>
    public Task<RuleSet> Resolve(IServiceProvider services, CancellationToken cancellationToken)
    {
        return Task.FromResult(new RuleSet(ToRule()));
    }

    /// <summary>
    /// Both permits must be enabled. The result does not depend on the order: Unavailable wins over Disabled, Disabled over Enabled
    /// (same as <see cref="Operator.And"/> for <see cref="RuleSet"/>). Reasons of the permits with the resulting status are joined.
    /// </summary>
    public static Permit operator &(Permit left, Permit right)
    {
        var status = Rank(left.Status, PermitStatus.Unavailable, PermitStatus.Disabled) >= Rank(right.Status, PermitStatus.Unavailable, PermitStatus.Disabled)
            ? left.Status
            : right.Status;
        return Combine(status, left, right);
    }

    /// <summary>
    /// At least one permit must be enabled. The result does not depend on the order: Enabled wins over Disabled, Disabled over Unavailable
    /// (same as <see cref="Operator.Or"/> for <see cref="RuleSet"/>). Reasons of the permits with the resulting status are joined.
    /// </summary>
    public static Permit operator |(Permit left, Permit right)
    {
        var status = Rank(left.Status, PermitStatus.Enabled, PermitStatus.Disabled) >= Rank(right.Status, PermitStatus.Enabled, PermitStatus.Disabled)
            ? left.Status
            : right.Status;
        return Combine(status, left, right);
    }

    private static int Rank(PermitStatus status, PermitStatus strongest, PermitStatus middle)
    {
        return status == strongest ? 2 : status == middle ? 1 : 0;
    }

    private static Permit Combine(PermitStatus status, Permit left, Permit right)
    {
        var leftReason = left.Status == status ? left.Reason : string.Empty;
        var rightReason = right.Status == status ? right.Reason : string.Empty;
        if (string.IsNullOrWhiteSpace(leftReason) || leftReason == rightReason)
        {
            return new Permit(status, rightReason);
        }

        return string.IsNullOrWhiteSpace(rightReason)
            ? new Permit(status, leftReason)
            : new Permit(status, leftReason + ReasonSeparator + rightReason);
    }

    /// <inheritdoc/>
    public bool Equals(Permit other) => Status == other.Status && Reason == other.Reason;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Permit other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => ((int)Status * 397) ^ Reason.GetHashCode();

    /// <summary>
    /// Compares status and reason.
    /// </summary>
    public static bool operator ==(Permit left, Permit right) => left.Equals(right);

    /// <summary>
    /// Compares status and reason.
    /// </summary>
    public static bool operator !=(Permit left, Permit right) => !left.Equals(right);

    /// <summary>
    /// Status and reason, for debugging.
    /// </summary>
    public override string ToString() => string.IsNullOrEmpty(Reason) ? Status.ToString() : $"{Status}: {Reason}";
}

/// <summary>
/// Status of a <see cref="Permit"/>. <see cref="Unavailable"/> is zero, so an unset permit hides the element.
/// </summary>
public enum PermitStatus
{
    /// <summary>
    /// The element is not rendered. Default value.
    /// </summary>
    Unavailable = 0,

    /// <summary>
    /// The element is rendered and can be used.
    /// </summary>
    Enabled = 1,

    /// <summary>
    /// The element is rendered but can not be used.
    /// </summary>
    Disabled = 2
}
