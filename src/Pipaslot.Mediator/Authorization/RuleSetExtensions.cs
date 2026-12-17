namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Evaluation of a <see cref="RuleSet"/> that needs no service, e.g. rules received in a result DTO.
/// </summary>
public static class RuleSetExtensions
{
    /// <summary>
    /// Only the access the rules resolve to, without formatting a reason. The same outcome as <see cref="IRuleSetEvaluator.Evaluate"/>
    /// and <see cref="MediatorExtensions.Authorize"/>: <see cref="RuleOutcome.Ignored"/> is <see cref="AccessType.Deny"/>, and a null
    /// <paramref name="rules"/> (a property the handler did not set) is <see cref="AccessType.Unavailable"/>.
    /// </summary>
    /// <remarks>
    /// Use it for an element that is only shown, hidden or disabled. When the UI also explains a refusal (e.g. a tooltip of a
    /// disabled button), use <see cref="IRuleSetEvaluator"/>, which formats the reason as well.
    /// </remarks>
    public static AccessType GetAccess(this RuleSet? rules)
    {
        return rules is null ? AccessType.Unavailable : rules.Reduce().Outcome.ToAccessType();
    }

    /// <summary>
    /// True only when <see cref="GetAccess"/> is <see cref="AccessType.Allow"/>, the same answer as
    /// <see cref="AuthorizeRequestResponse.IsAllowed"/>. A null <paramref name="rules"/> is not allowed.
    /// </summary>
    /// <remarks>
    /// Each call reduces the rules again; when several of these checks apply to the same rules, call <see cref="GetAccess"/> once.
    /// </remarks>
    public static bool IsAllowed(this RuleSet? rules) => rules.GetAccess() == AccessType.Allow;

    /// <summary>
    /// True when <see cref="GetAccess"/> is <see cref="AccessType.Allow"/> or <see cref="AccessType.Deny"/>, i.e. the element is
    /// shown, the same answer as <see cref="AuthorizeRequestResponse.IsAvailable"/>. A null <paramref name="rules"/> is not available.
    /// </summary>
    /// <remarks>
    /// Each call reduces the rules again; when several of these checks apply to the same rules, call <see cref="GetAccess"/> once.
    /// </remarks>
    public static bool IsAvailable(this RuleSet? rules) => rules.GetAccess() is AccessType.Allow or AccessType.Deny;

    /// <summary>
    /// True when <see cref="GetAccess"/> is <see cref="AccessType.Unavailable"/> or <see cref="AccessType.Deny"/>, i.e. the element
    /// can not be used, the same answer as <see cref="AuthorizeRequestResponse.IsDisabled"/>. A null <paramref name="rules"/> is disabled.
    /// </summary>
    /// <remarks>
    /// Each call reduces the rules again; when several of these checks apply to the same rules, call <see cref="GetAccess"/> once.
    /// </remarks>
    public static bool IsDisabled(this RuleSet? rules) => rules.GetAccess() is AccessType.Unavailable or AccessType.Deny;
}
