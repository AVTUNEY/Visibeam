using System.Globalization;
using Visibeam.Analytics.Lists;
using Visibeam.Components.Marks;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public static class ValueMarks
{
    public static Mark? Of(ReportFilter filter) => filter.Values.Count == 1 ? Of(filter.Field, filter.Values[0]) : null;

    public static Mark? Of(ListKind kind, ListRow row) => kind is ListKind.Regions or ListKind.Cities ? Mark.Flag(row.Country) : kind switch
    {
        ListKind.Countries => Of(FilterField.Country, row.Value),
        ListKind.Browsers => Of(FilterField.Browser, row.Value),
        ListKind.OperatingSystems => Of(FilterField.OperatingSystem, row.Value),
        ListKind.Devices => Of(FilterField.Device, row.Value),
        ListKind.Referrers => Of(FilterField.Referrer, row.Value),
        ListKind.Channels => Of(FilterField.Channel, row.Value),
        _ => null,
    };

    public static Mark? Of(FilterField field, string value) => field switch
    {
        FilterField.Country => Mark.Flag(value),
        FilterField.Browser => Mark.Browser(value),
        FilterField.OperatingSystem => Mark.OperatingSystem(value),
        FilterField.Device => Mark.Device(value),
        FilterField.Referrer => Mark.Referrer(value),
        FilterField.Channel when short.TryParse(value, CultureInfo.InvariantCulture, out var number) => Mark.Channel((Channel)number),
        _ => null,
    };
}
