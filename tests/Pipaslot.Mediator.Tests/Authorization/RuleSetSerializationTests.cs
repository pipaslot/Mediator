using System.Text.Json;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Authorization.Formatting;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// JSON form of <see cref="RuleSet"/> and <see cref="Rule"/>: compact (simplified, no default values, enums as names) and readable
/// in both the compact and the full form. Which rules are dropped is covered by <see cref="RuleSet_SimplifyTests"/>.
/// </summary>
public class RuleSetSerializationTests
{
    [Fact]
    public void RuleSet_RoundtripSerialization_RestoresSimplifiedState()
    {
        // Arrange: create a complex structure with nested RuleSets and various Rules
        var root = new RuleSet(Operator.Or, [
            // First child: Add with two different rules
            new RuleSet(Operator.Add, [
                new Rule(name: "Role", value: "Admin", outcome: RuleOutcome.Allow, scope: RuleScope.Identity),
                new Rule(name: "Claim", value: "CanEdit", outcome: RuleOutcome.Deny, scope: RuleScope.State)
            ]),

            // Second child: And with nested Or set inside
            new RuleSet(Operator.And, [
                new RuleSet(Operator.Or, [
                    new Rule(name: "Feature", value: "ExperimentalX", outcome: RuleOutcome.Unavailable, scope: RuleScope.State),
                    new Rule(name: "Toggle", value: "Beta", outcome: RuleOutcome.Ignored, scope: RuleScope.Identity)
                ])
            ])
        ]);

        // Act: serialize and then deserialize using a converter for Rule
        var json = JsonSerializer.Serialize(root);
        var clone = JsonSerializer.Deserialize<RuleSet>(json)!;

        // Assert: entire state is restored (operators, rules, and all rule properties)
        AssertRuleSetEqual(root.Simplify(), clone);
    }

    [Fact]
    public void RuleSet_RoundtripWithIgnoreReadOnlyProperties_RestoresSimplifiedState()
    {
        var options = new JsonSerializerOptions { IgnoreReadOnlyProperties = true };
        var root = new RuleSet(Operator.And, [
            new Rule(name: "Role", value: "Admin", outcome: RuleOutcome.Allow, scope: RuleScope.Identity),
            new Rule(name: "Claim", value: "CanEdit", outcome: RuleOutcome.Unavailable, scope: RuleScope.State)
        ]);

        var clone = JsonSerializer.Deserialize<RuleSet>(JsonSerializer.Serialize(root, options), options)!;

        AssertRuleSetEqual(root.Simplify(), clone);
    }

    [Fact]
    public void RuleSet_Serialize_OmitsDefaultValuesAndWritesEnumsAsNames()
    {
        var root = new RuleSet(Operator.Or, [Rule.Allow("Allowed."), new Rule("Role", "Admin", RuleOutcome.Allow, RuleScope.Identity)]);

        var json = JsonSerializer.Serialize(root);

        Assert.Equal("{\"Operator\":\"Or\",\"Rules\":[{\"Value\":\"Allowed.\",\"Outcome\":\"Allow\"},{\"Name\":\"Role\",\"Value\":\"Admin\",\"Outcome\":\"Allow\",\"Scope\":\"Identity\"}]}", json);
    }

    [Fact]
    public void RuleSet_Serialize_RulesThatDidNotDecideAreNotWritten()
    {
        var root = new RuleSet(Rule.Deny("Denied."), Rule.Allow("Allowed."), Rule.UnavailableIf(false, "Hidden."));

        var json = JsonSerializer.Serialize(root);

        Assert.Equal("{\"Rules\":[{\"Value\":\"Denied.\"}]}", json);
    }

    [Fact]
    public void RuleSet_RoundtripOfComplexStructure_EvaluatesToSameOutcomeAndReason()
    {
        var evaluator = new RuleSetEvaluator(new DefaultNodeFormatter());
        var root = (Rule.Deny("First.") + Rule.Deny("Second.")) & (Rule.Allow("Third.") | Rule.Unavailable("Fourth."));

        var clone = JsonSerializer.Deserialize<RuleSet>(JsonSerializer.Serialize(root))!;

        var expected = evaluator.Evaluate(root);
        var actual = evaluator.Evaluate(clone);
        Assert.Equal((expected.Access, expected.Reason), (actual.Access, actual.Reason));
    }

    [Fact]
    public void RuleSet_RoundtripOfDefaultValues_RestoresSimplifiedState()
    {
        var root = new RuleSet(Rule.Deny("Denied."), Rule.Allow(), new Rule(Rule.DefaultName, "", RuleOutcome.Deny));

        var clone = JsonSerializer.Deserialize<RuleSet>(JsonSerializer.Serialize(root))!;

        AssertRuleSetEqual(root.Simplify(), clone);
    }

    [Fact]
    public void RuleSet_RoundtripWithCamelCaseNamingAndStringEnums_RestoresSimplifiedState()
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        var root = new RuleSet(Operator.Or, [
            new Rule(name: "Role", value: "Admin", outcome: RuleOutcome.Allow, scope: RuleScope.Identity),
            new Rule(name: "Claim", value: "CanEdit", outcome: RuleOutcome.Unavailable)
        ]);

        var clone = JsonSerializer.Deserialize<RuleSet>(JsonSerializer.Serialize(root, options), options)!;

        AssertRuleSetEqual(root.Simplify(), clone);
    }

    [Fact]
    public void RuleSet_DeserializeFullForm_RestoresEntireState()
    {
        const string json = "{\"Operator\":2,\"Rules\":[{\"Scope\":1,\"Outcome\":1,\"Name\":\"Role\",\"Value\":\"Admin\"}],\"RuleSets\":[]}";

        var set = JsonSerializer.Deserialize<RuleSet>(json)!;

        AssertRuleSetEqual(new RuleSet(Operator.Or, [new Rule("Role", "Admin", RuleOutcome.Allow, RuleScope.Identity)]), set);
    }

    private static void AssertRuleSetEqual(RuleSet expected, RuleSet actual)
    {
        Assert.Equal(expected.Operator, actual.Operator);

        // Compare rules in order
        Assert.Equal(expected.Rules.Count, actual.Rules.Count);
        for (var i = 0; i < expected.Rules.Count; i++)
        {
            var er = expected.Rules[i];
            var ar = actual.Rules[i];
            Assert.Equal(er.Name, ar.Name);
            Assert.Equal(er.Value, ar.Value);
            Assert.Equal(er.Scope, ar.Scope);
            Assert.Equal(er.Outcome, ar.Outcome);
        }

        // Compare child rule sets recursively in order
        Assert.Equal(expected.RuleSets.Count, actual.RuleSets.Count);
        for (var i = 0; i < expected.RuleSets.Count; i++)
        {
            AssertRuleSetEqual(expected.RuleSets[i], actual.RuleSets[i]);
        }
    }
}