using Visibeam.Analytics.Vitals;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Vitals;

public sealed class VitalChoices(ReportAddress address)
{
    private const string VitalKey = "vital";
    private const string PercentileKey = "show";
    private const string FieldKey = "by";
    private const string OrderKey = "order";

    public static IReadOnlyList<WebVital> Vitals { get; } = Enum.GetValues<WebVital>();

    public static IReadOnlyList<VitalPercentile> Percentiles { get; } = [VitalPercentile.P75, VitalPercentile.P50, VitalPercentile.P95];

    public static IReadOnlyList<VitalPercentile> ShownPercentiles { get; } = [VitalPercentile.P50, VitalPercentile.P75, VitalPercentile.P95];

    public static IReadOnlyList<VitalOrder> Orders { get; } = Enum.GetValues<VitalOrder>();

    public WebVital Vital => address.Choice(VitalKey, Vitals);

    public VitalPercentile Percentile => address.Choice(PercentileKey, Percentiles);

    public FilterField Field => address.Choice(FieldKey, VitalsListQuery.Fields);

    public VitalOrder Order => address.Choice(OrderKey, Orders);

    public string Of(WebVital vital) => address.Choose(VitalKey, vital, Vitals).Url;

    public string Of(VitalPercentile percentile) => address.Choose(PercentileKey, percentile, Percentiles).Url;

    public string Of(FilterField field) => address.Choose(FieldKey, field, VitalsListQuery.Fields).Url;

    public string Of(VitalOrder order) => address.Choose(OrderKey, order, Orders).Url;

    public double? Value(VitalSpread spread) => Percentile switch
    {
        VitalPercentile.P50 => spread.Median,
        VitalPercentile.P95 => spread.Slowest,
        _ => spread.Typical,
    };
}
