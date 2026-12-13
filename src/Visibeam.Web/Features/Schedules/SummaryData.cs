using Visibeam.Analytics.Explaining;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Schedules;

public sealed record SummaryData(
    DateOnly First,
    DateOnly Last,
    DateRange Period,
    TimeZoneInfo Zone,
    HeadlineResult Now,
    HeadlineResult Before,
    Explanation Explanation,
    IReadOnlyList<(ListKind Kind, IReadOnlyList<ListRow> Rows)> Lists);
