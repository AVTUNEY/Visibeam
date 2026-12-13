using Visibeam.Analytics.Retention;

namespace Visibeam.Web.Api.Contracts;

internal sealed record RetentionRow(DateOnly Day, long Visitors, IReadOnlyList<RetentionReturn> Returned)
{
    public static RetentionRow Of(RetentionDay day) =>
        new(day.Day, day.Visitors, [.. day.Returned.OrderBy(static item => item.Key).Select(static item => new RetentionReturn(item.Key, item.Value))]);
}
