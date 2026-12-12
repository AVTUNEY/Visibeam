using System.Globalization;
using Visibeam.Analytics.Lists;
using Visibeam.Components.Marks;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public static class ValueMarks
{
    public static Mark? Of(ReportFilter filter) => filter.Values.Count == 1 ? Of(filter.Field, filter.Values[0]) : null;

    public static Mark? Of(ListKind kind, ListRow row) => Of(ListFields.Of(kind), row.Value, row.Country);

    public static Mark? Of(FilterField field, string value, string? country) =>
        field is FilterField.Region or FilterField.City ? Mark.Flag(country) : Of(field, value);

    public static Mark? Of(FilterField field, string value) => field switch
    {
        FilterField.Country => Mark.Flag(value),
        FilterField.Browser => Mark.Browser(value),
        FilterField.OperatingSystem => Mark.OperatingSystem(value),
        FilterField.Device => Mark.Device(value),
        FilterField.Referrer => Mark.Referrer(value),
        FilterField.ReferrerBrand => Mark.Referrer(ReferrerBrands.DomainOf(value)),
        FilterField.Channel when short.TryParse(value, CultureInfo.InvariantCulture, out var number) => Mark.Channel((Channel)number),
        _ => null,
    };
}
