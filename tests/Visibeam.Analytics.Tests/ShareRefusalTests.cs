using System.Reflection;
using Visibeam.Analytics.Events;
using Visibeam.Analytics.Properties;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Realtime;
using Visibeam.Analytics.Revenue;
using Visibeam.Analytics.Sessions;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class ShareRefusalTests(TestDatabase database)
{
    private static readonly string[] _summaries =
    [
        "AttributionQuery", "BreakdownQuery", "ChangeQuery", "DateQuery", "ErrorSeriesQuery", "ErrorTotalsQuery", "ErrorValuesQuery", "EventNamesQuery",
        "EventSeriesQuery", "EventTotalsQuery", "ExplanationQuery", "FunnelQuery", "GoalQuery", "HeadlineQuery", "JourneyQuery", "ListQuery", "MovementQuery", "NumberQuery", "PropertyBreakdownQuery",
        "PropertyNamesQuery", "PropertySeriesQuery", "PropertyTotalsQuery", "PropertyValueQuery", "RetentionQuery", "RevenueBreakdownQuery", "RevenueCurrenciesQuery", "RevenueEventsQuery",
        "RevenueSeriesQuery", "RevenueTotalsQuery", "SeriesQuery", "SessionTotalsQuery", "SiteActivityQuery", "SiteTrendQuery", "ValueQuery", "VitalsListQuery",
        "VitalsSeriesQuery", "VitalsSummaryQuery", "WeeklyQuery", "WindowQuery",
    ];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<string> QueriesOfSingleVisitors() =>
        [.. QueryTypes().Select(static type => type.Name).Except(_summaries, StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(QueriesOfSingleVisitors))]
    public async Task Query_ThatIsNotKnownAsASummaryRefusesShares(string name)
    {
        var site = await TestSite.CreateAsync(database);
        await using var session = await database.Sessions.OpenAsync(await new TestShares(database).OpenAsync(site.Tenant), Token);
        var run = QueryTypes().Single(type => type.Name == name).GetMethod("RunAsync")!;
        var arguments = run.GetParameters().Select(parameter => Argument(parameter.ParameterType, session, site)).ToArray();

        await Assert.ThrowsAsync<NotSharedException>(() => (Task)run.Invoke(null, arguments)!);
    }

    [Fact]
    public async Task Streams_OfSingleVisitorsRefuseSharesToo()
    {
        var site = await TestSite.CreateAsync(database);
        await using var session = await database.Sessions.OpenAsync(await new TestShares(database).OpenAsync(site.Tenant), Token);

        await RefusesAsync(EventLogQuery.StreamAsync(session, site.Scope(), new(default), Token));
        await RefusesAsync(SessionListQuery.StreamAsync(session, site.Scope(), null, Token));
        await RefusesAsync(PropertyTableQuery.StreamAsync(session, site.Scope(), PropertySubject.Events(null), Token));
        await RefusesAsync(RevenueBuyersQuery.StreamAsync(session, site.Scope(), new(new("EUR"), default), Token));
    }

    [Fact]
    public void Queries_OfSingleVisitorsAreCovered() =>
        Assert.Superset(
            new HashSet<string> { nameof(EventLogQuery), nameof(RecentEventsQuery), nameof(SessionListQuery), nameof(SessionProfileQuery), nameof(PropertyTableQuery) },
            QueriesOfSingleVisitors().Select(static row => row.Data).ToHashSet());

    private static Task<NotSharedException> RefusesAsync<T>(IAsyncEnumerable<T> rows) =>
        Assert.ThrowsAsync<NotSharedException>(async () => await rows.GetAsyncEnumerator(Token).MoveNextAsync());

    private static IEnumerable<Type> QueryTypes() => typeof(ReportSql).Assembly.GetTypes()
        .Where(static type => type.Name.EndsWith("Query", StringComparison.Ordinal)
            && type.GetMethods(BindingFlags.Public | BindingFlags.Static).Any(static method => method.GetParameters() is [{ ParameterType.Name: nameof(TenantSession) }, ..]));

    private static object? Argument(Type type, TenantSession session, TestSite site) =>
        type == typeof(TenantSession) ? session
        : type == typeof(Domain.Reporting.ReportScope) ? site.Scope()
        : type == typeof(CancellationToken) ? Token
        : type.IsValueType ? Activator.CreateInstance(type) : null;
}
