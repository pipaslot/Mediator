using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pipaslot.Mediator.Authorization.Serialization;

/// <summary>
/// Writes a <see cref="Rule"/> without the values that equal their defaults (<see cref="Rule.DefaultName"/>, <see cref="RuleOutcome.Deny"/>,
/// <see cref="RuleScope.State"/>), so rules sent to the UI in result DTOs stay small. Reads both the compact and the full form.
/// </summary>
internal sealed class RuleJsonConverter : JsonConverter<Rule>
{
    private const string NameProperty = nameof(Rule.Name);
    private const string ValueProperty = nameof(Rule.Value);
    private const string OutcomeProperty = nameof(Rule.Outcome);
    private const string ScopeProperty = nameof(Rule.Scope);

    public override Rule Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected an object for {nameof(Rule)}.");
        }

        var name = Rule.DefaultName;
        var value = string.Empty;
        var outcome = RuleOutcome.Deny;
        var scope = RuleScope.State;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var property = reader.GetString();
            reader.Read();
            if (JsonNames.Is(property, NameProperty))
            {
                name = reader.GetString() ?? Rule.DefaultName;
            }
            else if (JsonNames.Is(property, ValueProperty))
            {
                value = reader.GetString() ?? string.Empty;
            }
            else if (JsonNames.Is(property, OutcomeProperty))
            {
                outcome = JsonSerializer.Deserialize<RuleOutcome>(ref reader, options);
            }
            else if (JsonNames.Is(property, ScopeProperty))
            {
                scope = JsonSerializer.Deserialize<RuleScope>(ref reader, options);
            }
            else
            {
                reader.Skip();
            }
        }

        return new Rule(name, value, outcome, scope);
    }

    public override void Write(Utf8JsonWriter writer, Rule rule, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        if (rule.Name != Rule.DefaultName)
        {
            writer.WriteString(JsonNames.Of(NameProperty, options), rule.Name);
        }

        if (!string.IsNullOrEmpty(rule.Value))
        {
            writer.WriteString(JsonNames.Of(ValueProperty, options), rule.Value);
        }

        if (rule.Outcome != RuleOutcome.Deny)
        {
            writer.WritePropertyName(JsonNames.Of(OutcomeProperty, options));
            JsonSerializer.Serialize(writer, rule.Outcome, options);
        }

        if (rule.Scope != RuleScope.State)
        {
            writer.WritePropertyName(JsonNames.Of(ScopeProperty, options));
            JsonSerializer.Serialize(writer, rule.Scope, options);
        }

        writer.WriteEndObject();
    }
}
