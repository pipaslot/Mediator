namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Evaluates a <see cref="RuleSet"/> into the same <see cref="AuthorizeRequestResponse"/> that <see cref="MediatorExtensions.Authorize"/>
/// returns, without a call to the server. Registered by <c>AddMediator</c>; inject it into a component that receives rules in a result DTO.
/// </summary>
/// <remarks>
/// Meant for rules sent to the UI as a property of a result DTO (e.g. <c>RuleSet CanAssign</c> of a detail), so that a page with
/// several buttons gets all of them in the same call as its data, and the handler of the action returns the same rules from its
/// authorization. The rules are reduced the same way the authorization pipeline does, and the reason is formatted by the registered
/// <see cref="Formatting.INodeFormatter"/> with <see cref="Formatting.INodeFormatter.FormatReason"/>, i.e. without the introductory
/// text used in exception messages. To change the wording, replace the formatter (<c>ReplaceNodeFormatter</c>), not this service.
/// <para>
/// When the element needs only to be shown, hidden or disabled and never explains why, use <see cref="RuleSetExtensions.GetAccess"/>
/// instead: it needs no service and does not format the reason.
/// </para>
/// <para>
/// A null rule set (a property the handler did not set) evaluates to <see cref="AccessType.Unavailable"/>, so an element bound to it
/// stays hidden. The serialized rules expose their whole structure to the client; when that is not acceptable, evaluate them already
/// on the server and send only the result. What the UI shows is only a hint, the pipeline enforces the authorization.
/// </para>
/// </remarks>
public interface IRuleSetEvaluator
{
    /// <summary>
    /// Reduces <paramref name="rules"/> to its outcome and formats the reason.
    /// </summary>
    AuthorizeRequestResponse Evaluate(RuleSet? rules);
}
