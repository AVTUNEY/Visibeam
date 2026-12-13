using Visibeam.Analytics.Changes;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Breakdown;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Compare;

public sealed class CompareChoices(ReportAddress address)
{
    public const string FieldKey = "by";
    public const string ValueSort = "value";
    public const string NowSort = "now";
    public const string BeforeSort = "before";
    public const string ChangeSort = "change";

    public TableChoices Table { get; } = new(address);

    public FilterField Field => BreakdownFields.Parse(address.Choice(FieldKey)) is { } chosen && address.Shows(chosen) ? chosen : FilterField.Path;

    public HeadlineMetric Metric => address.Choice(HeadlineReadouts.MetricKey, HeadlineReadouts.Metrics);

    public string Sort => Table.Sort is ValueSort or BeforeSort or ChangeSort ? Table.Sort : NowSort;

    public ReportAddress Choose(FilterField field) => address
        .Choose(FieldKey, field == FilterField.Path ? null : BreakdownFields.Code(field))
        .Choose("q", null).Choose("page", null);

    public ChangeRequest Request(ValueNames names) => new(
        new([Field]) { Names = names.For([Field]), Search = Table.Search, Offset = Table.Offset, Limit = TableChoices.RowsPerPage })
    {
        Metric = Metric,
        Column = Sort switch
        {
            ValueSort => ChangeColumn.Value,
            BeforeSort => ChangeColumn.Before,
            ChangeSort => ChangeColumn.Change,
            _ => ChangeColumn.Now,
        },
        IsAscending = Table.IsAscending(byNature: Sort == ValueSort),
    };
}
