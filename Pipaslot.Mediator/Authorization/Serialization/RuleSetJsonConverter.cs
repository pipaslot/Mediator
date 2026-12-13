using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pipaslot.Mediator.Authorization.Serialization;

/// <summary>
/// Writes a <see cref="RuleSet"/> simplified to the rules that decided the outcome (see <see cref="RuleSet.Simplify()"/>), without
/// <see cref="Operator.Add"/> and without empty collections, so rules sent to the UI in result DTOs stay small. The outcome and the
/// reason evaluated from the payload are the same as from the original set, the rules that did not apply are not sent.
/// Reads both the compact and the full form.
/// </summary>
internal sealed class RuleSetJsonConverter : JsonConverter<RuleSet>
{
    private const string OperatorProperty = nameof(RuleSet.Operator);
    private const string RulesProperty = nameof(RuleSet.Rules);
    private const string RuleSetsProperty = nameof(RuleSet.RuleSets);

    public override RuleSet Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected an object for {nameof(RuleSet)}.");
        }

        var @operator = Operator.Add;
        List<Rule>? rules = null;
        List<RuleSet>? sets = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var property = reader.GetString();
            reader.Read();
            if (JsonNames.Is(property, OperatorProperty))
            {
                @operator = JsonNames.ReadEnum<Operator>(ref reader);
            }
            else if (JsonNames.Is(property, RulesProperty))
            {
                rules = JsonSerializer.Deserialize<List<Rule>>(ref reader, options);
            }
            else if (JsonNames.Is(property, RuleSetsProperty))
            {
                sets = JsonSerializer.Deserialize<List<RuleSet>>(ref reader, options);
            }
            else
            {
                reader.Skip();
            }
        }

        var result = new RuleSet(@operator);
        result.Rules.AddRange(rules ?? []);
        result.RuleSets.AddRange(sets ?? []);
        return result;
    }

    public override void Write(Utf8JsonWriter writer, RuleSet set, JsonSerializerOptions options)
    {
        WriteSimplified(writer, set.Simplify(), options);
    }

    // Nested sets are written directly, the whole tree is already simplified
    private static void WriteSimplified(Utf8JsonWriter writer, RuleSet set, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        if (set.Operator != Operator.Add)
        {
            writer.WriteString(JsonNames.Of(OperatorProperty, options), set.Operator.ToString());
        }

        if (set.Rules.Count > 0)
        {
            writer.WritePropertyName(JsonNames.Of(RulesProperty, options));
            JsonSerializer.Serialize(writer, set.Rules, options);
        }

        if (set.RuleSets.Count > 0)
        {
            writer.WritePropertyName(JsonNames.Of(RuleSetsProperty, options));
            writer.WriteStartArray();
            foreach (var child in set.RuleSets)
            {
                WriteSimplified(writer, child, options);
            }

            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }
}

internal static class JsonNames
{
    public static string Of(string property, JsonSerializerOptions options) => options.PropertyNamingPolicy?.ConvertName(property) ?? property;

    // Case-insensitive, so that a payload written with any naming policy is read back
    public static bool Is(string? json, string property) => string.Equals(json, property, StringComparison.OrdinalIgnoreCase);

    // Enums are written as names, readable for anyone inspecting the payload; numbers are still accepted
    public static TEnum ReadEnum<TEnum>(ref Utf8JsonReader reader) where TEnum : struct, Enum
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return (TEnum)Enum.ToObject(typeof(TEnum), reader.GetInt32());
        }

        var text = reader.GetString();
        return Enum.TryParse<TEnum>(text, true, out var value)
            ? value
            : throw new JsonException($"'{text}' is not a valid {typeof(TEnum).Name}.");
    }
}
