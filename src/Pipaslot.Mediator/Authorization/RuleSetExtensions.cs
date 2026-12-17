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
}
