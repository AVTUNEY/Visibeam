using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests;

public sealed class TimeZoneNamesTests(TestDatabase database)
{
    [Fact]
    public async Task Find_GivesNamesTheDatabaseKnows()
    {
        var known = (await database.ScalarAsync<string[]>("select array_agg(name) from pg_timezone_names")).ToHashSet(StringComparer.Ordinal);
        string[] reportedByBrowsers = ["Asia/Calcutta", "Europe/Kiev", "Asia/Saigon", "America/Buenos_Aires", "Asia/Katmandu", "US/Pacific", "Asia/Tbilisi", "UTC"];
        var found = reportedByBrowsers
            .Concat(TimeZoneInfo.GetSystemTimeZones().Select(static zone => zone.Id))
            .Select(TimeZoneNames.Find)
            .OfType<TimeZoneInfo>()
            .Select(static zone => zone.Id)
            .ToArray();

        Assert.True(found.Length > reportedByBrowsers.Length);
        Assert.Superset(found.ToHashSet(StringComparer.Ordinal), known);
    }

    [Theory]
    [InlineData("Asia/Calcutta", "Asia/Kolkata")]
    [InlineData("Europe/Kiev", "Europe/Kyiv")]
    [InlineData("Asia/Tbilisi", "Asia/Tbilisi")]
    [InlineData("Mars/Olympus", null)]
    [InlineData(null, null)]
    public void Find_TranslatesFormerNames(string? name, string? expected) => Assert.Equal(expected, TimeZoneNames.Find(name)?.Id);
}
