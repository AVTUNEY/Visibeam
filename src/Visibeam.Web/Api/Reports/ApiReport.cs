using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Api.Reports;

internal sealed class ApiReport(TenantSessions sessions, ReportRequest request, IStringLocalizer<Text> text, CancellationToken cancellationToken)
{
    private const int MostBuckets = 2_000;

    public Site Site => request.Context.Site;

    public WorkspaceAccess Access => request.Context.Access;

    public ReportRequest Request => request;

    public ReportScope Scope => request.Scope;

    public ReportAddress Address => request.Address;

    public TimeZoneInfo Zone => request.Context.Zone;

    public IStringLocalizer<Text> Text => text;

    public ValueNames Names { get; } = new(text);

    public CancellationToken Cancellation => cancellationToken;

    public Period Period => ToPeriod(request.Scope.Range);

    public Period? ComparedPeriod => request.Before is { } before ? ToPeriod(before.Range) : null;

    public DateTimeOffset Local(DateTimeOffset moment) => TimeZoneInfo.ConvertTime(moment, Zone);

    public NamedValue Name(FilterField field, string value) => new(field, value, value.Length == 0 ? "" : Names.Of(field, value));

    public async Task<T> ReadAsync<T>(Func<TenantSession, Task<T>> query)
    {
        await using var session = await sessions.OpenAsync(Access, cancellationToken);
        return await query(session);
    }

    public Task<(T Now, T? Before)> CompareAsync<T>(Func<TenantSession, ReportScope, Task<T>> query)
        where T : class => ReadAsync(async session => (
            await query(session, request.Scope), request.Before is { } before ? await query(session, before) : null));

    public async Task<Answer<TNumbers>> AnswerAsync<T, TNumbers>(Func<TenantSession, ReportScope, Task<T>> query, Func<T, TNumbers> map)
        where T : class
        where TNumbers : class
    {
        var (now, before) = await CompareAsync(query);
        return new(Period, ComparedPeriod, map(now), before is null ? null : map(before));
    }

    public async Task<Reading<Series<TPoint>>> SeriesAsync<T, TPoint>(
        UnitQuery choices, Func<TenantSession, ReportScope, BucketUnit, Task<IReadOnlyList<T>>> query, Func<T, TPoint> map)
        where TPoint : class
    {
        var unit = choices.Unit?.Value ?? request.Unit;
        if (Math.Max(Buckets(request.Scope.Range, unit), request.Before is { } earlier ? Buckets(earlier.Range, unit) : 0) > MostBuckets)
        {
            return ApiProblems.Invalid(ApiTexts.With("problem.TooFine", MostBuckets));
        }

        var (now, before) = await CompareAsync((session, scope) => query(session, scope, unit));
        return new Series<TPoint>(Period, ComparedPeriod, unit, [.. now.Select(map)], before?.Select(map).ToArray());
    }

    public Reading<TablePage<T>> Page<T>(IEnumerable<T> items, long total, PageRequest page, bool isCompared = false)
        where T : class => new TablePage<T>(Period, isCompared ? ComparedPeriod : null, page.Skip < total ? [.. items] : [], total, page.Number, page.Size);

    private static double Buckets(DateRange range, BucketUnit unit) => unit switch
    {
        BucketUnit.Minute => range.Length.TotalMinutes,
        BucketUnit.Hour => range.Length.TotalHours,
        _ => range.Length.TotalDays / (unit == BucketUnit.Day ? 1 : 28),
    };

    private Period ToPeriod(DateRange range) => new(Local(range.From), Local(range.Until), Zone.Id);
}
