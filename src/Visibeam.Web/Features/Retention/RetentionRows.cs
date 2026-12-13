using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Retention;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Retention;

internal sealed class RetentionRows(IReadOnlyList<RetentionDay> days, DateOnly lastDay, RetentionFigure figure, ReportFormat format, IStringLocalizer<Text> text)
{
    public const int RowsPerPage = 31;

    private int LastColumn => Math.Clamp(lastDay.DayNumber - days[0].Day.DayNumber, 0, RetentionQuery.LastDay);

    public IReadOnlyList<string> Columns() => [.. Enumerable.Range(0, LastColumn + 1).Select(day => text["RetentionDay", day].Value)];

    public IReadOnlyList<TintRow> Rows(int page) =>
        [.. days.Reverse().Skip(new PageRequest(page, RowsPerPage).Within(days.Count).Skip).Take(RowsPerPage).Select(Row)];

    private TintRow Row(RetentionDay day) => new(
        format.Date(day.Day),
        format.Number(day.Visitors),
        [.. Enumerable.Range(0, LastColumn + 1).Select(later => day.Day.AddDays(later) > lastDay ? null : Cell(day, later))]);

    private TintCell Cell(RetentionDay day, int later)
    {
        var returned = day.Returned.GetValueOrDefault(later);
        var share = (double)returned / day.Visitors;
        return new(
            figure == RetentionFigure.Share ? format.Percent(share) : format.Number(returned),
            Math.Sqrt(share),
            text["RetentionOf", format.Number(returned), format.Number(day.Visitors)]);
    }
}
