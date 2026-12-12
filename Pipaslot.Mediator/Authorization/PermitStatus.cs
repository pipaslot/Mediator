namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Status of a <see cref="Permit"/>. <see cref="Unavailable"/> is zero, so an unset permit hides the element.
/// </summary>
/// <remarks>
/// A separate type from <see cref="AccessType"/>, whose zero value is <see cref="AccessType.Deny"/>: the default value of a struct
/// is always all zeros and can not be redefined.
/// </remarks>
public enum PermitStatus
{
    /// <summary>
    /// The element is not rendered. Default value. Evaluated from <see cref="RuleOutcome.Unavailable"/>.
    /// </summary>
    Unavailable = 0,

    /// <summary>
    /// The element is rendered and can be used. Evaluated from <see cref="RuleOutcome.Allow"/>.
    /// </summary>
    Enabled = 1,

    /// <summary>
    /// The element is rendered but can not be used. Evaluated from <see cref="RuleOutcome.Deny"/>, or from
    /// <see cref="RuleOutcome.Ignored"/> when no rule applied, the same as the pipeline does.
    /// </summary>
    Disabled = 2
}
