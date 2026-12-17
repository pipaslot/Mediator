using System;
using Pipaslot.Mediator.Authorization.Serialization;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Rule and RuleImpact can lead in three different states: Unavailable, Deny, Allow
/// Default state is Deny. This state is applied also when no rule was defined.
/// </summary>
[JsonConverter(typeof(RuleJsonConverter))]
public class Rule : IPolicy
{
    /// <summary>
    /// Default rule that is always evaluated as <see cref="AccessType.Deny"/> when not combined with other other rules
    /// </summary>
    public static readonly Rule Default = new (RuleOutcome.Ignored, string.Empty);
    
    /// <summary>
    /// Whether the outcome may change during the user's session; <see cref="AuthorizeRequestResponse.IsIdentityStatic"/> is
    /// true only when every rule has <see cref="RuleScope.Identity"/>.
    /// </summary>
    public RuleScope Scope { get; }

    /// <summary>
    /// Outcome of this rule alone; the containing <see cref="RuleSet"/> combines it with its siblings.
    /// </summary>
    public RuleOutcome Outcome { get; }

    /// <summary>
    /// Default rule name if not specified. It is used in cases where the value should serve as a sentence or when we want to prevent additional formatting.
    /// </summary>
    public const string DefaultName = "RuleWithReasoning";

    /// <summary>
    /// Name can be used also as kind like Authentication, Claim, Role or any custom name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Represents subject of the validation depending on the rule name. 
    /// It can contain name of role or claim required for the operation.
    /// </summary>
    public string Value { get; }

    internal Rule(RuleOutcome outcome, string value) : this(DefaultName, value, outcome)
    {
    }
    
    /// <summary>
    /// Creates a named rule. The node formatter phrases the reason from <paramref name="name"/> and <paramref name="value"/>,
    /// e.g. a role rule from the role name; for a free-text reason use <see cref="Allow"/>/<see cref="Deny"/>/<see cref="Unavailable"/> instead.
    /// </summary>
    [JsonConstructor]
    public Rule(string name, string value, RuleOutcome outcome = RuleOutcome.Deny, RuleScope scope = RuleScope.State)
    {
        Name = name;
        Value = value;
        Scope = scope;
        Outcome = outcome;
    }

    /// <summary>
    /// Creates a named rule that is <see cref="RuleOutcome.Allow"/> when <paramref name="granted"/> is true and
    /// <see cref="RuleOutcome.Deny"/> otherwise.
    /// </summary>
    public Rule(string name, string value, bool granted, RuleScope scope = RuleScope.State)
    {
        Name = name;
        Value = value;
        Scope = scope;
        Outcome = granted ? RuleOutcome.Allow : RuleOutcome.Deny;
    }

    /// <summary>
    /// Wraps this rule in a <see cref="RuleSet"/> with <see cref="Operator.Add"/>.
    /// </summary>
    public Task<RuleSet> Resolve(IServiceProvider services, CancellationToken cancellationToken)
    {
        var set = new RuleSet(this);
        return Task.FromResult(set);
    }

    /// <summary>
    /// Create a rule/policy depending on the state of the application and provide feedback to the user
    /// </summary>
    /// <param name="reason">Text stating the fact that holds true when access is granted (e.g. "Is the assigned agent of the ticket"). Often left empty, since a successful check rarely needs explaining.</param>
    /// <returns>Rule with Allow outcome</returns>
    public static Rule Allow(string reason = "")
    {
        return new Rule(RuleOutcome.Allow, reason);
    }

    /// <summary>
    /// Create a rule/policy depending on the state of the application and provide feedback to the user
    /// </summary>
    /// <param name="reason">Text stating the requirement needed to pass, phrased as an actionable statement (e.g. "Must be the assigned agent of the ticket"), consistent with the style used by built-in rules such as RolePolicy ("Role 'X' is required.").</param>
    /// <returns>Rule with Deny outcome</returns>
    public static Rule Deny(string reason = "")
    {
        return new Rule(RuleOutcome.Deny, reason);
    }

    /// <summary>
    /// Create a rule/policy depending on the state of the application and provide feedback to the user
    /// </summary>
    /// <param name="reason">Text stating the requirement needed for the operation to become available, phrased as an actionable statement (e.g. "The ticket must be open"), the same way a Deny reason would be.</param>
    /// <returns>Rule with Undefined outcome</returns>
    public static Rule Unavailable(string reason = "")
    {
        return new Rule(RuleOutcome.Unavailable, reason);
    }

    /// <summary>
    /// Create a rule/policy depending on the state of the application and provide feedback to the user
    /// </summary>
    /// <param name="condition">Condition</param>
    /// <remarks>
    /// Typically an override combined with | (e.g. an extended permission that bypasses the regular rules), where an Ignored rule is skipped.
    /// When it decides, its reason becomes <see cref="AuthorizeRequestResponse.Reason"/> returned by <c>IMediator.Authorize</c> and
    /// <see cref="IRuleSetEvaluator.Evaluate"/>, so the UI can explain why the user may perform an operation the regular rules would refuse.
    /// </remarks>
    /// <param name="reason">Reason applied when condition is TRUE, i.e. when the rule allows the operation. Should state the fact that holds true (e.g. "Users with extended permission can edit any ticket at any time.").</param>
    /// <returns>Returns Allow if the condition is true, otherwise returns Ignored</returns>
    public static Rule AllowIf(bool condition, string reason = "")
    {
        return new Rule(
            condition ? RuleOutcome.Allow : RuleOutcome.Ignored,
            condition ? reason : string.Empty);
    }

    /// <summary>
    /// Create a rule/policy depending on the state of the application and provide feedback to the user
    /// </summary>
    /// <param name="condition">Condition</param>
    /// <param name="reason">Reason applied when condition is TRUE, i.e. when the rule denies the operation. Should state the requirement needed to pass, phrased as an actionable statement (e.g. "Must be the assigned agent of the ticket"), consistent with the style used by built-in rules such as RolePolicy ("Role 'X' is required.").</param>
    /// <returns>Returns Deny if the condition is true, otherwise returns Ignored</returns>
    public static Rule DenyIf(bool condition, string reason = "")
    {
        return new Rule(
            condition ? RuleOutcome.Deny : RuleOutcome.Ignored,
            condition ? reason : string.Empty);
    }

    /// <summary>
    /// Create Rule/Policy depending on application state
    /// </summary>
    /// <param name="condition">Condition</param>
    /// <param name="reason">Reason applied when condition is TRUE, i.e. when the rule makes the operation unavailable. Should state the requirement needed for it to become available, phrased as an actionable statement (e.g. "The ticket must be open"), the same way a Deny reason would be.</param>
    /// <returns>Returns Unavailable if the condition is true, otherwise returns Ignored</returns>
    public static Rule UnavailableIf(bool condition, string reason = "")
    {
        return new Rule(
            condition ? RuleOutcome.Unavailable : RuleOutcome.Ignored,
            condition ? reason : string.Empty);
    }

    /// <summary>
    /// Rule that always decides: Allow when <paramref name="condition"/> holds, otherwise Deny with <paramref name="reason"/>.
    /// </summary>
    /// <remarks>
    /// The condition states what must hold for the operation to be permitted, the reason states that requirement for the user.
    /// Use <see cref="RequireAvailable"/> when an unmet condition means the operation does not apply in the current state (hidden in the UI)
    /// rather than that the user is not permitted to do it (disabled in the UI).
    /// Unlike <see cref="DenyIf"/>, which resolves to Ignored when its condition is false, this rule never resolves to Ignored,
    /// so it can be combined with &amp;, where an Ignored rule counts as denied.
    /// </remarks>
    /// <example><code>Rule.Require(user.IsStaff(), "Only the staff can escalate a ticket.")</code></example>
    /// <param name="condition">What must hold for the operation to be permitted.</param>
    /// <param name="reason">Reason applied when condition is FALSE. Should state the requirement needed to pass, phrased as an actionable statement (e.g. "Must be the assigned agent of the ticket"), consistent with the style used by built-in rules such as RolePolicy ("Role 'X' is required.").</param>
    /// <returns>Returns Allow if the condition is true, otherwise returns Deny</returns>
    public static Rule Require(bool condition, string reason)
    {
        return new Rule(
            condition ? RuleOutcome.Allow : RuleOutcome.Deny,
            condition ? string.Empty : reason);
    }

    /// <summary>
    /// Rule that always decides: Allow when <paramref name="condition"/> holds, otherwise Unavailable with <paramref name="reason"/>.
    /// </summary>
    /// <remarks>
    /// The condition states what must hold for the operation to be available in the current state, the reason states that requirement for the user.
    /// Use <see cref="Require"/> when an unmet condition means the user is not permitted to do the operation.
    /// Unlike <see cref="UnavailableIf"/>, which resolves to Ignored when its condition is false, this rule never resolves to Ignored,
    /// so it can be combined with &amp;, where an Ignored rule counts as denied.
    /// </remarks>
    /// <example><code>Rule.RequireAvailable(ticket.Status != TicketStatus.Closed, "The ticket is closed.")</code></example>
    /// <param name="condition">What must hold for the operation to be available.</param>
    /// <param name="reason">Reason applied when condition is FALSE. Should state the requirement needed for the operation to become available, phrased as an actionable statement (e.g. "The ticket must be open"), the same way a Deny reason would be.</param>
    /// <returns>Returns Allow if the condition is true, otherwise returns Unavailable</returns>
    public static Rule RequireAvailable(bool condition, string reason)
    {
        return new Rule(
            condition ? RuleOutcome.Allow : RuleOutcome.Unavailable,
            condition ? string.Empty : reason);
    }

    /// <summary>
    /// Create a rule/policy depending on the state of the application and provide feedback to the user
    /// </summary>
    /// <param name="condition">Condition</param>
    /// <param name="allowReason">Reason applied when condition is TRUE. Should state the fact that holds true (e.g. "Is the assigned agent of the ticket"); often left empty since a successful check rarely needs explaining.</param>
    /// <param name="denyReason">Reason applied when condition is FALSE. Should state the requirement needed to pass, phrased as an actionable statement (e.g. "Must be the assigned agent of the ticket"), consistent with the style used by built-in rules such as RolePolicy ("Role 'X' is required.").</param>
    /// <returns>Returns Allow if the condition is true, otherwise returns Deny</returns>
    [Obsolete("Use Rule.Require(condition, reason). Will be removed in version 11.")]
    public static Rule AllowOrDeny(bool condition, string allowReason = "", string denyReason = "")
    {
        return new Rule(
            condition ? RuleOutcome.Allow : RuleOutcome.Deny,
            condition ? allowReason : denyReason);
    }

    /// <summary>
    /// Create a rule/policy depending on the state of the application and provide feedback to the user
    /// </summary>
    /// <param name="condition">Condition</param>
    /// <param name="denyReason">Reason applied when condition is TRUE. Should state the requirement needed to pass, phrased as an actionable statement (e.g. "Must be the assigned agent of the ticket"), consistent with the style used by built-in rules such as RolePolicy ("Role 'X' is required.").</param>
    /// <param name="allowReason">Reason applied when condition is FALSE. Should state the fact that holds true (e.g. "Is the assigned agent of the ticket"); often left empty since a successful check rarely needs explaining.</param>
    /// <returns>Returns Deny if the condition is true, otherwise returns Allow</returns>
    [Obsolete("Use Rule.Require(!condition, reason). Will be removed in version 11.")]
    public static Rule DenyOrAllow(bool condition, string denyReason = "", string allowReason = "")
    {
        return new Rule(
            condition ? RuleOutcome.Deny : RuleOutcome.Allow,
            condition ? denyReason : allowReason);
    }

    /// <summary>
    /// Combines both rules into a new <see cref="RuleSet"/> with <see cref="Operator.Add"/>.
    /// </summary>
    public static RuleSet operator +(Rule rule1, Rule rule2)
    {
        return new RuleSet(Operator.Add, [rule1, rule2]);
    }

    /// <summary>
    /// Combines both rules into a new <see cref="RuleSet"/> with <see cref="Operator.And"/>.
    /// </summary>
    public static RuleSet operator &(Rule rule1, Rule rule2)
    {
        return new RuleSet(Operator.And, [rule1, rule2]);
    }

    /// <summary>
    /// Combines both rules into a new <see cref="RuleSet"/> with <see cref="Operator.Or"/>.
    /// </summary>
    public static RuleSet operator |(Rule rule1, Rule rule2)
    {
        return new RuleSet(Operator.Or, [rule1, rule2]);
    }

    /// <summary>
    /// Wraps the rule in a <see cref="RuleSet"/> with <see cref="Operator.Add"/>.
    /// </summary>
    public static implicit operator RuleSet(Rule rule)
    {
        return new RuleSet(rule);
    }
}