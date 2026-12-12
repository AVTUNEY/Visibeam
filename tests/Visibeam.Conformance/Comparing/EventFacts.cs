using System.Globalization;
using Visibeam.Domain.Events;

namespace Visibeam.Conformance.Comparing;

public sealed class EventFacts
{
    public const int ComparedDecimals = 8;

    private readonly SortedDictionary<string, string> _facts = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, string> Values => _facts;

    public void Add(string name, string value) => _facts.Add(name, value);

    public void Add(string name, decimal value)
    {
        if (value != 0)
        {
            _facts.Add(name, Text(value));
        }
    }

    public void Name(string key, PropertyKind kind, long count) => Add($"property[{key}, {kind}]", count);

    public void Value(string key, string value, long count) => Add($"{key}.value[{value}]", count);

    public void Bucket(string key, string value, string bucket, long count) => Add($"{key}.over[{value}, {bucket}]", count);

    public void Cell(int row, string key, string value) => Add($"row{row}[{key}]", value);

    public static string Text(decimal value) => value.ToString("0.############", CultureInfo.InvariantCulture);
}
