using Pipaslot.Mediator.Authorization.Formatting;
using System;
using System.Collections.Generic;
using System.Linq;
using Pipaslot.Mediator.Authorization.Serialization;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Provides connection between policies and rules
/// Define one or more rules aggregated with AND or OR operator.
/// By wrapping two RuleSets in parent RuleSet you can define condition like: ( ( Rule1 OR Rule2 ) AND ( Rule3 OR Rule4 ) )
/// </summary>
/// <remarks>
/// What a resolved <see cref="IPolicy"/> becomes - the evaluated tree, not the request to evaluate one. It is kept as a
/// tree rather than collapsed to a boolean so the refusal can be explained: <see cref="Reduce"/> prunes it to the branch
/// that decided the outcome, which the node formatters then render into a human-readable reason for the client.
/// <para>
/// The <see cref="Operator"/> decides how child outcomes combine, and the three of them differ in more than strictness:
/// <see cref="Operator.And"/> treats an <see cref="RuleOutcome.Ignored"/> child as a denial, while
/// <see cref="Operator.Or"/> and <see cref="Operator.Add"/> skip it. A set with no deciding child denies under
/// <see cref="Operator.And"/> and stays <see cref="RuleOutcome.Ignored"/> otherwise - so an empty policy never grants
/// access. Compose with the <c>+</c>/<c>&amp;</c>/<c>|</c> operators rather than filling the collections by hand.
/// </para>
/// </remarks>
[JsonConverter(typeof(RuleSetJsonConverter))]
public class RuleSet : IPolicy
{
    /// <inheritdoc cref="Rule.Default"/>
    public static readonly RuleSet Default = new (Rule.Default);

    /// <summary>
    /// How the outcomes of <see cref="Rules"/> and <see cref="RuleSets"/> are combined into the outcome of this set.
    /// </summary>
    public Operator Operator { get; }

    /// <summary>
    /// Rules evaluated directly by this set.
    /// </summary>
    public List<Rule> Rules { get; set; } = [];

    /// <summary>
    /// Nested sets, each combining its own children with its own <see cref="Operator"/>.
    /// </summary>
    public List<RuleSet> RuleSets { get; set; } = [];

    /// <summary>
    /// Iterate through all rules and rule sets
    /// </summary>
    public IEnumerable<Rule> RulesRecursive => Rules.Concat(RuleSets.SelectMany(s => s.RulesRecursive));

    /// <summary>
    /// Creates an empty set with <see cref="Operator.Add"/>.
    /// </summary>
    public RuleSet() : this(Operator.Add)
    {
    }

    /// <summary>
    /// Creates an empty set.
    /// </summary>
    [JsonConstructor]
    public RuleSet(Operator @operator)
    {
        Operator = @operator;
    }

    /// <summary>
    /// Nests <paramref name="sets"/> under a new set with <see cref="Operator.Add"/>.
    /// </summary>
    public RuleSet(params RuleSet[] sets) : this(Operator.Add, sets)
    {
    }

    /// <summary>
    /// Nests <paramref name="sets"/> under a new set with <paramref name="operator"/>.
    /// </summary>
    public RuleSet(Operator @operator, ICollection<RuleSet> sets)
    {
        Operator = @operator;
        RuleSets.AddRange(sets);
    }

    /// <summary>
    /// Creates a set of <paramref name="rules"/> with <see cref="Operator.Add"/>.
    /// </summary>
    public RuleSet(params Rule[] rules) : this(Operator.Add, rules)
    {
    }

    /// <summary>
    /// Creates a set of <paramref name="rules"/> with <paramref name="operator"/>.
    /// </summary>
    public RuleSet(Operator @operator, ICollection<Rule> rules)
    {
        Operator = @operator;
        Rules.AddRange(rules);
    }

    /// <summary>
    /// Creates a set of rules with <paramref name="operator"/>; the <c>params</c> form of the matching constructor.
    /// </summary>
    public static RuleSet Create(Operator @operator, params Rule[] set)
    {
        return new RuleSet(@operator, set);
    }

    /// <summary>
    /// Nests sets under a new set with <paramref name="operator"/>; the <c>params</c> form of the matching constructor.
    /// </summary>
    public static RuleSet Create(Operator @operator, params RuleSet[] set)
    {
        return new RuleSet(@operator, set);
    }

    /// <summary>
    /// Copy containing only the rules that decided the outcome. Applied by the JSON converter, so rules sent to the UI do not carry
    /// the ones that do not apply. Nesting levels with a single child are removed and identical rules of one set are kept once.
    /// Evaluates to the same outcome and reason as the original, except that a duplicated reason is listed once.
    /// </summary>
    /// <remarks>
    /// <see cref="AuthorizeRequestResponse.IsIdentityStatic"/> is kept: when a dropped rule had <see cref="RuleScope.State"/> and all
    /// kept ones have <see cref="RuleScope.Identity"/>, the first kept rule gets <see cref="RuleScope.State"/>.
    /// </remarks>
    internal RuleSet Simplify()
    {
        var (item, _) = Simplify(Reduce());
        var simplified = item as RuleSet ?? new RuleSet((Rule)item);
        if (!IsIdentityOnly(this) && IsIdentityOnly(simplified))
        {
            // A dropped rule depended on the state. Keep that information, so the result is not taken as identity-static.
            MarkStateDependent(simplified);
        }

        return simplified;
    }

    private static bool IsIdentityOnly(RuleSet set) => set.RulesRecursive.All(r => r.Scope == RuleScope.Identity);

    private static void MarkStateDependent(RuleSet set)
    {
        if (ReplaceFirstRuleWithStateScope(set))
        {
            return;
        }

        // No rule left to carry the scope. An ignored rule changes neither the outcome nor the reason of a set without rules.
        set.Rules.Add(new Rule(Rule.DefaultName, string.Empty, RuleOutcome.Ignored));
    }

    private static bool ReplaceFirstRuleWithStateScope(RuleSet set)
    {
        if (set.Rules.Count > 0)
        {
            var rule = set.Rules[0];
            set.Rules[0] = new Rule(rule.Name, rule.Value, rule.Outcome);
            return true;
        }

        return set.RuleSets.Any(ReplaceFirstRuleWithStateScope);
    }

    // Returns a Rule or a RuleSet with its outcome. A set with a single child of the same outcome is replaced by the child and
    // identical rules of one set are kept once: neither changes the outcome, and the formatter skips such levels anyway.
    private static (object Item, RuleOutcome Outcome) Simplify(IRecursiveNode node)
    {
        if (node is RuleNode ruleNode)
        {
            return (ruleNode.Rule, ruleNode.Outcome);
        }

        var children = new List<(object Item, RuleOutcome Outcome)>();
        foreach (var child in node.Children)
        {
            var simplified = Simplify(child);
            if (simplified.Item is Rule rule && children.Exists(c => c.Item is Rule other && IsSame(rule, other)))
            {
                continue;
            }

            children.Add(simplified);
        }

        if (children.Count == 1 && children[0].Outcome == node.Outcome)
        {
            return children[0];
        }

        var set = new RuleSet(node.Operator);
        foreach (var (item, _) in children)
        {
            if (item is Rule rule)
            {
                set.Rules.Add(rule);
            }
            else
            {
                set.RuleSets.Add((RuleSet)item);
            }
        }

        return (set, node.Outcome);
    }

    private static bool IsSame(Rule a, Rule b)
    {
        return a.Name == b.Name && a.Value == b.Value && a.Outcome == b.Outcome && a.Scope == b.Scope;
    }

    /// <summary>
    /// Collapses the tree to the branch responsible for the outcome, dropping everything that did not contribute to it.
    /// This is what the node formatters render into the reason shown to the user.
    /// </summary>
    public IRecursiveNode Reduce()
    {
        var children = RuleSets
            .Select(s => s.Reduce())
            .ToArray();

        var rules = Rules
            .Select(r => (IRecursiveNode)new RuleNode(r));

        var combined = children
            .Concat(rules)
            .ToList();
        if (Operator == Operator.Add)
        {
            return ReduceWithAdd(combined);
        }

        if (Operator == Operator.And)
        {
            return ReduceWithAnd(combined);
        }

        if (Operator == Operator.Or)
        {
            return ReduceWithOr(combined);
        }

        throw new NotSupportedException($"Operator '{Operator}' can not be used for RuleSet.");
    }

    private RuleSetNode ReduceWithAdd(IEnumerable<IRecursiveNode> children)
    {
        var denied = new List<IRecursiveNode>();
        var unavailable = new List<IRecursiveNode>();
        var allowed = new List<IRecursiveNode>();
        foreach (var rule in children)
        {
            var outcome = rule.Outcome;
            if (outcome == RuleOutcome.Ignored)
            {
                continue;
            }

            if (outcome == RuleOutcome.Unavailable)
            {
                unavailable.Add(rule);
            }

            if (outcome == RuleOutcome.Deny)
            {
                denied.Add(rule);
            }

            if (outcome == RuleOutcome.Allow)
            {
                allowed.Add(rule);
            }
        }

        if (unavailable.Any())
        {
            return new RuleSetNode(this, unavailable, RuleOutcome.Unavailable);
        }

        if (denied.Any())
        {
            return new RuleSetNode(this, denied, RuleOutcome.Deny);
        }

        if (allowed.Any())
        {
            return new RuleSetNode(this, allowed, RuleOutcome.Allow);
        }

        return new RuleSetNode(this, Array.Empty<IRecursiveNode>(), RuleOutcome.Ignored);
    }

    private RuleSetNode ReduceWithAnd(IEnumerable<IRecursiveNode> rules)
    {
        var denied = new List<IRecursiveNode>();
        var unavailable = new List<IRecursiveNode>();
        var allowed = new List<IRecursiveNode>();
        foreach (var rule in rules)
        {
            var outcome = rule.Outcome;
            if (outcome == RuleOutcome.Unavailable)
            {
                unavailable.Add(rule);
            }

            if (outcome is RuleOutcome.Deny or RuleOutcome.Ignored)
            {
                denied.Add(rule);
            }

            if (outcome == RuleOutcome.Allow)
            {
                allowed.Add(rule);
            }
        }

        if (unavailable.Any())
        {
            return new RuleSetNode(this, unavailable, RuleOutcome.Unavailable);
        }

        if (denied.Any())
        {
            return new RuleSetNode(this, denied, RuleOutcome.Deny);
        }

        if (allowed.Any())
        {
            return new RuleSetNode(this, allowed, RuleOutcome.Allow);
        }

        return new RuleSetNode(this, Array.Empty<IRecursiveNode>(), RuleOutcome.Deny);
    }

    private RuleSetNode ReduceWithOr(IEnumerable<IRecursiveNode> rules)
    {
        var denied = new List<IRecursiveNode>();
        var unavailable = new List<IRecursiveNode>();
        var allowed = new List<IRecursiveNode>();
        foreach (var rule in rules)
        {
            var outcome = rule.Outcome;
            if (outcome == RuleOutcome.Ignored)
            {
                continue;
            }

            if (outcome == RuleOutcome.Allow)
            {
                allowed.Add(rule);
            }

            if (outcome == RuleOutcome.Unavailable)
            {
                unavailable.Add(rule);
            }

            if (outcome == RuleOutcome.Deny)
            {
                denied.Add(rule);
            }
        }

        if (allowed.Any())
        {
            return new RuleSetNode(this, allowed, RuleOutcome.Allow);
        }

        if (denied.Any())
        {
            return new RuleSetNode(this, denied, RuleOutcome.Deny);
        }

        if (unavailable.Any())
        {
            return new RuleSetNode(this, unavailable, RuleOutcome.Unavailable);
        }

        return new RuleSetNode(this, Array.Empty<IRecursiveNode>(), RuleOutcome.Ignored);
    }

    /// <summary>
    /// Returns this set; it is already resolved.
    /// </summary>
    public Task<RuleSet> Resolve(IServiceProvider services, CancellationToken cancellationToken)
    {
        return Task.FromResult(this);
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.Add"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator +(RuleSet set, Rule rule)
    {
        var res = new RuleSet(Operator.Add);
        res.RuleSets.Add(set);
        res.Rules.Add(rule);
        return res;
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.Add"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator +(Rule rule, RuleSet set)
    {
        var res = new RuleSet(Operator.Add);
        res.RuleSets.Add(set);
        res.Rules.Add(rule);
        return res;
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.Add"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator +(RuleSet set1, RuleSet set2)
    {
        var res = new RuleSet(Operator.Add);
        res.RuleSets.Add(set1);
        res.RuleSets.Add(set2);
        return res;
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.And"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator &(RuleSet set, Rule rule)
    {
        var res = new RuleSet(Operator.And);
        res.RuleSets.Add(set);
        res.Rules.Add(rule);
        return res;
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.And"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator &(Rule rule, RuleSet set)
    {
        var res = new RuleSet(Operator.And);
        res.RuleSets.Add(set);
        res.Rules.Add(rule);
        return res;
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.And"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator &(RuleSet set1, RuleSet set2)
    {
        var res = new RuleSet(Operator.And);
        res.RuleSets.Add(set1);
        res.RuleSets.Add(set2);
        return res;
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.Or"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator |(RuleSet set, Rule rule)
    {
        var res = new RuleSet(Operator.Or);
        res.RuleSets.Add(set);
        res.Rules.Add(rule);
        return res;
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.Or"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator |(Rule rule, RuleSet set)
    {
        var res = new RuleSet(Operator.Or);
        res.RuleSets.Add(set);
        res.Rules.Add(rule);
        return res;
    }

    /// <summary>
    /// Nests both operands under a new set with <see cref="Operator.Or"/>; the operands are not flattened.
    /// </summary>
    public static RuleSet operator |(RuleSet set1, RuleSet set2)
    {
        var res = new RuleSet(Operator.Or);
        res.RuleSets.Add(set1);
        res.RuleSets.Add(set2);
        return res;
    }
}