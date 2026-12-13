using System.Text.Json;
using Pipaslot.Mediator.Authorization;

namespace Pipaslot.Mediator.Tests.Authorization;

public class RuleSetSerializationTests
{
    [Fact]
    public void RuleSet_RoundtripSerialization_RestoresEntireState()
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
        AssertRuleSetEqual(root, clone);
    }

    [Fact]
    public void RuleSet_RoundtripWithIgnoreReadOnlyProperties_RestoresEntireState()
    {
        var options = new JsonSerializerOptions { IgnoreReadOnlyProperties = true };
        var root = new RuleSet(Operator.And, [
            new Rule(name: "Role", value: "Admin", outcome: RuleOutcome.Allow, scope: RuleScope.Identity),
            new Rule(name: "Claim", value: "CanEdit", outcome: RuleOutcome.Unavailable, scope: RuleScope.State)
        ]);

        var clone = JsonSerializer.Deserialize<RuleSet>(JsonSerializer.Serialize(root, options), options)!;

        AssertRuleSetEqual(root, clone);
    }

    [Fact]
    public void RuleSet_Serialize_OmitsDefaultValuesAndWritesEnumsAsNames()
    {
        var root = new RuleSet(Rule.Deny("Denied."), Rule.Allow());

        var json = JsonSerializer.Serialize(root);

        Assert.Equal("{\"Rules\":[{\"Value\":\"Denied.\"},{\"Outcome\":\"Allow\"}]}", json);
    }

    [Fact]
    public void RuleSet_RoundtripOfDefaultValues_RestoresEntireState()
    {
        var root = new RuleSet(Rule.Deny("Denied."), Rule.Allow(), new Rule(Rule.DefaultName, "", RuleOutcome.Deny));

        var clone = JsonSerializer.Deserialize<RuleSet>(JsonSerializer.Serialize(root))!;

        AssertRuleSetEqual(root, clone);
    }

    [Fact]
    public void RuleSet_RoundtripWithCamelCaseNamingAndStringEnums_RestoresEntireState()
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        var root = new RuleSet(Operator.Or, [
            new Rule(name: "Role", value: "Admin", outcome: RuleOutcome.Allow, scope: RuleScope.Identity),
            new Rule(name: "Claim", value: "CanEdit", outcome: RuleOutcome.Unavailable)
        ]);

        var clone = JsonSerializer.Deserialize<RuleSet>(JsonSerializer.Serialize(root, options), options)!;

        AssertRuleSetEqual(root, clone);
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