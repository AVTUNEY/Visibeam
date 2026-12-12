using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Changes;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Values;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Export;

public sealed class ExportTables(IStringLocalizer<Text> text)
{
    private readonly ValueNames _names = new(text);

    public async Task WriteAsync(Stream output, TenantSession session, ReportScope scope, BreakdownRequest request, CancellationToken cancellationToken)
    {
        await using var file = new CsvWriter(output);
        var fields = request.Values.Fields;
        await file.WriteAsync(
            [.. KeyHeaders(fields), .. Headers("Visitors", "Visits", "Views", "Bounces", "BounceRate", "VisitSeconds")], cancellationToken);
        await foreach (var row in BreakdownQuery.StreamAsync(session, scope, request with { Values = All(request.Values) }, cancellationToken))
        {
            await file.WriteAsync([.. Keys(fields, row.Key), .. Numbers(row.Numbers)], cancellationToken);
        }
    }

    public async Task WriteAsync(
        Stream output, TenantSession session, ReportScope scope, DateRange before, ChangeRequest request, CancellationToken cancellationToken)
    {
        await using var file = new CsvWriter(output);
        var fields = request.Values.Fields;
        string[] metrics = [text["Visitors"], text["Views"]];
        await file.WriteAsync(
            [
                .. KeyHeaders(fields),
                .. metrics.SelectMany(metric => new[] { metric, text["ColumnBefore", metric], text["ColumnDifference", metric] }).Select(CsvText.Words),
            ],
            cancellationToken);
        await foreach (var row in ChangeQuery.StreamAsync(session, scope, before, request with { Values = All(request.Values) }, cancellationToken))
        {
            await file.WriteAsync([.. Keys(fields, row.Key), .. Pair(row.Now.Visitors, row.Before.Visitors), .. Pair(row.Now.Views, row.Before.Views)], cancellationToken);
        }
    }

    private static ValueSelection All(ValueSelection values) => values with { Offset = 0, Limit = null };

    private static IEnumerable<string> Pair(long now, long before) => [CsvText.Number(now), CsvText.Number(before), CsvText.Number(now - before)];

    private static IEnumerable<string> Numbers(HeadlineResult numbers) =>
    [
        CsvText.Number(numbers.Visitors),
        CsvText.Number(numbers.Visits),
        CsvText.Number(numbers.Views),
        CsvText.Number(numbers.Bounces),
        CsvText.Number(numbers.BounceRate),
        CsvText.Number(numbers.AverageVisitSeconds),
    ];

    private static bool HasOwnCountry(IReadOnlyList<FilterField> fields) =>
        fields.Any(static field => field is FilterField.Region or FilterField.City) && !fields.Contains(FilterField.Country);

    private IEnumerable<string> Headers(params string[] names) => names.Select(name => CsvText.Words(text[name]));

    private IEnumerable<string> KeyHeaders(IReadOnlyList<FilterField> fields)
    {
        foreach (var field in fields)
        {
            yield return CsvText.Words(text[$"Field{field}"]);
            if (ValueNames.Has(field))
            {
                yield return CsvText.Words(text["CodeHeader", text[$"Field{field}"]]);
            }
        }

        if (HasOwnCountry(fields))
        {
            yield return CsvText.Words(text["FieldCountry"]);
        }
    }

    private IEnumerable<string> Keys(IReadOnlyList<FilterField> fields, ValueKey key)
    {
        for (var position = 0; position < fields.Count; position++)
        {
            var value = key.Values[position];
            yield return CsvText.Words(value.Length == 0 ? "" : _names.Of(fields[position], value));
            if (ValueNames.Has(fields[position]))
            {
                yield return CsvText.Words(value);
            }
        }

        if (HasOwnCountry(fields))
        {
            yield return CsvText.Words(key.Country is { } country ? ValueNames.Country(country) : "");
        }
    }
}
