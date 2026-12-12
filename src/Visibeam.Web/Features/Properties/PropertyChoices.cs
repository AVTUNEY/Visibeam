using Visibeam.Analytics.Properties;
using Visibeam.Domain.Events;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Properties;

public sealed class PropertyChoices(ReportAddress address)
{
    public const string PropertyKeyName = "property";
    public const string ValueName = "value";
    public const string StatisticName = "statistic";
    public const string PageName = "rows";

    private const char Separator = '.';

    public static IReadOnlyList<NumberStatistic> Statistics { get; } = Enum.GetValues<NumberStatistic>();

    public PropertyKey? Property => Parse(address.Choice(PropertyKeyName));

    public string? Value => address.Choice(ValueName);

    public NumberStatistic Statistic => address.Choice(StatisticName, Statistics);

    public int Page => address.PageChoice(PageName);

    public ReportAddress Of(PropertyKey property) => Without(address, keepPage: true).Choose(PropertyKeyName, Code(property));

    public ReportAddress Of(string? value) => address.Choose(ValueName, value);

    public ReportAddress Of(NumberStatistic statistic) => address.Choose(StatisticName, statistic, Statistics);

    public static ReportAddress Without(ReportAddress address, bool keepPage = false)
    {
        var plain = address.Choose(PropertyKeyName, null).Choose(ValueName, null).Choose(StatisticName, null);
        return keepPage ? plain : plain.Choose(PageName, null);
    }

    private static string Code(PropertyKey property) => $"{property.Kind.ToString().ToLowerInvariant()}{Separator}{property.Name}";

    private static PropertyKey? Parse(string? code)
    {
        var separator = code?.IndexOf(Separator, StringComparison.Ordinal) ?? -1;
        var kinds = Enum.GetValues<PropertyKind>().Where(kind => separator > 0 && code![..separator].Equals($"{kind}", StringComparison.OrdinalIgnoreCase)).ToArray();
        return kinds.Length == 1 ? new(code![(separator + 1)..], kinds[0]) : null;
    }
}
