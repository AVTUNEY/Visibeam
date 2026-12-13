using System.Text.Json;

namespace Visibeam.Ingestion.Recording;

internal static class MomentScanner
{
    private const int MostMoments = 100_000;
    private const int DeepestNesting = 1_000;
    private const int LastType = 6;

    private static readonly JsonReaderOptions _options = new() { MaxDepth = DeepestNesting };

    public static MomentSpan? Scan(ReadOnlySpan<byte> content)
    {
        var reader = new Utf8JsonReader(content, _options);
        try
        {
            return Scan(ref reader);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static MomentSpan? Scan(ref Utf8JsonReader reader)
    {
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartArray)
        {
            return null;
        }

        var span = new MomentSpan(0, double.MaxValue, double.MinValue);
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.StartObject || span.Count == MostMoments || ReadMoment(ref reader) is not { } moment)
            {
                return null;
            }

            span = new(span.Count + 1, Math.Min(span.First, moment), Math.Max(span.Last, moment));
        }

        return span.Count > 0 && !reader.Read() ? span : null;
    }

    private static double? ReadMoment(ref Utf8JsonReader reader)
    {
        double? moment = null;
        var hasType = false;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var isType = reader.ValueTextEquals("type"u8);
            var isMoment = reader.ValueTextEquals("timestamp"u8);
            reader.Read();
            if (isType)
            {
                hasType = reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var type) && type is >= 0 and <= LastType;
            }
            else if (isMoment && reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out var value) && double.IsFinite(value))
            {
                moment = value;
            }
            else
            {
                reader.Skip();
            }
        }

        return hasType ? moment : null;
    }
}
