using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Visibeam.Domain.Events;
using Visibeam.Domain.Text;

namespace Visibeam.Ingestion.Payloads;

internal static class PropertyReader
{
    private const int MaxDepth = 32;
    private const int MaxProperties = 200;
    private const int MaxMembers = 1_000;
    private const int LongestKey = FieldLengths.PropertyKey + 1;
    private const decimal NumberLimit = 1_000_000_000_000_000m;
    private const int NumberScale = 4;

    private static readonly JsonWriterOptions _compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static PayloadProblem? Read(JsonElement source, List<EventProperty> target)
    {
        if (source.ValueKind != JsonValueKind.Object)
        {
            return PayloadProblem.PropertiesNotAnObject;
        }

        var members = 0;
        return ReadObject(source, prefix: null, depth: 1, target, ref members);
    }

    private static PayloadProblem? ReadObject(JsonElement source, string? prefix, int depth, List<EventProperty> target, ref int members)
    {
        if (depth > MaxDepth)
        {
            return PayloadProblem.PropertiesTooDeep;
        }

        foreach (var member in source.EnumerateObject())
        {
            if (++members > MaxMembers)
            {
                return PayloadProblem.TooManyProperties;
            }

            var key = KeyOf(prefix, member.Name);
            var problem = member.Value.ValueKind == JsonValueKind.Object
                ? ReadObject(member.Value, key, depth + 1, target, ref members)
                : ReadValue(member.Value, key, target);
            if (problem is not null)
            {
                return problem;
            }
        }

        return null;
    }

    private static string KeyOf(string? prefix, string name)
    {
        var key = prefix is null ? name : $"{prefix}.{name}";
        return key.Length > LongestKey ? key[..LongestKey] : key;
    }

    private static PayloadProblem? ReadValue(JsonElement value, string key, List<EventProperty> target)
    {
        if (target.Count >= MaxProperties)
        {
            return PayloadProblem.TooManyProperties;
        }

        var safeKey = SafeText.Clean(key, FieldLengths.PropertyKey);
        if (safeKey is null)
        {
            return null;
        }

        switch (value.ValueKind)
        {
            case JsonValueKind.Number:
                return ReadNumber(value, safeKey, target);
            case JsonValueKind.True or JsonValueKind.False:
                target.Add(new(safeKey, PropertyKind.Boolean, value.ValueKind == JsonValueKind.True ? "true" : "false"));
                return null;
            case JsonValueKind.Array:
                target.Add(new(safeKey, PropertyKind.List, ListText(value)));
                return null;
            case JsonValueKind.String:
                target.Add(ReadText(safeKey, value.GetString()!));
                return null;
            default:
                target.Add(new(safeKey, PropertyKind.Text, null));
                return null;
        }
    }

    private static PayloadProblem? ReadNumber(JsonElement value, string key, List<EventProperty> target)
    {
        if (!value.TryGetDecimal(out var number) || Math.Abs(number) >= NumberLimit)
        {
            return PayloadProblem.NumberOutOfRange;
        }

        var rounded = Math.Round(number, NumberScale, MidpointRounding.AwayFromZero);
        target.Add(new(key, PropertyKind.Number, null, rounded));
        return null;
    }

    private static EventProperty ReadText(string key, string text) =>
        IsoDate.TryParse(text, out var date)
            ? new(key, PropertyKind.Date, null, Date: date)
            : new(key, PropertyKind.Text, SafeText.Clean(text, FieldLengths.PropertyText) ?? "");

    private static string? ListText(JsonElement value)
    {
        var json = SafeText.Clean(CompactJson(value), int.MaxValue);
        return json?.Length <= FieldLengths.PropertyText ? json : null;
    }

    private static string CompactJson(JsonElement value)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, _compact))
        {
            value.WriteTo(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
