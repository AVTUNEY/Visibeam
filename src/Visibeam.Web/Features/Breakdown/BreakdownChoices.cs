using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Values;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Breakdown;

public sealed class BreakdownChoices(ReportAddress address, IReadOnlyList<FilterField> fields, bool keepsEmpty, bool needsAnyValue = false)
{
    public const string Standard = "visitors";

    private static readonly (string Code, BreakdownColumn Column)[] _numbers =
    [
        (Standard, BreakdownColumn.Visitors),
        ("visits", BreakdownColumn.Visits),
        ("views", BreakdownColumn.Views),
        ("bounces", BreakdownColumn.BounceRate),
        ("time", BreakdownColumn.VisitDuration),
    ];

    public static IReadOnlyList<(string Code, BreakdownColumn Column)> Numbers => _numbers;

    public IReadOnlyList<FilterField> Fields => fields;

    public TableChoices Table { get; } = new(address);

    public string Sort => Field >= 0 || _numbers.Any(item => item.Code == Table.Sort) ? Table.Sort! : Standard;

    private int Field => fields.Select(BreakdownFields.Code).ToList().IndexOf(Table.Sort ?? "");

    public BreakdownRequest Request(ValueNames names) => new(
        new(fields)
        {
            Names = names.For(fields),
            KeepsEmpty = keepsEmpty,
            NeedsAnyValue = needsAnyValue,
            Search = Table.Search,
            Offset = Table.Offset,
            Limit = TableChoices.RowsPerPage,
        })
    {
        Column = Field >= 0 ? BreakdownColumn.Value : _numbers.First(item => item.Code == Sort).Column,
        Field = Math.Max(Field, 0),
        IsAscending = Table.IsAscending(byNature: Field >= 0),
    };
}
