using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Visibeam.Components.Controls;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Monitoring;
using Visibeam.Web.Features.Vitals;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Tests;

public sealed class VitalNamesTests
{
    private readonly VitalNames _names = new(
        new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider().GetRequiredService<IStringLocalizer<Text>>(),
        new ReportFormat(CultureInfo.GetCultureInfo("en"), TimeZoneInfo.Utc, new("h", "m", "s", "k", "M", "B", "pts")));

    public VitalNamesTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

    [Theory]
    [InlineData(WebVital.Lcp, 2534.4, "2.53 s")]
    [InlineData(WebVital.Inp, 199.6, "200 ms")]
    [InlineData(WebVital.Cls, 0.12345, "0.123")]
    [InlineData(WebVital.Ttfb, null, "–")]
    public void Values_CarryTheirUnit(WebVital vital, double? value, string expected) => Assert.Equal(expected, _names.Value(vital, value));

    [Theory]
    [InlineData(WebVital.Lcp, 2500, 2501, 4001)]
    [InlineData(WebVital.Inp, 200, 201, 501)]
    [InlineData(WebVital.Cls, 0.1, 0.11, 0.26)]
    [InlineData(WebVital.Fcp, 1800, 1801, 3001)]
    [InlineData(WebVital.Ttfb, 800, 801, 1801)]
    public void Grades_FollowThePublicThresholds(WebVital vital, double good, double fair, double poor)
    {
        var threshold = VitalThreshold.Of(vital);

        Assert.Equal([VitalGrade.Good, VitalGrade.Fair, VitalGrade.Poor], new[] { good, fair, poor }.Select(threshold.Grade));
        Assert.Equal(("Good", IconName.Check), (_names.GradeCell(vital, good).Text, _names.GradeCell(vital, good).Icon));
    }
}
