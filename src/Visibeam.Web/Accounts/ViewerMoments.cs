using System.Globalization;
using Visibeam.Components.Formatting;

namespace Visibeam.Web.Accounts;

public sealed class ViewerMoments(IHttpContextAccessor http)
{
    private static readonly DurationUnits _unused = new("", "", "", "", "", "", "");

    public TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById(ViewerPreferences.Read(http.HttpContext).TimeZoneId);

    public string Show(DateTimeOffset moment) => new ReportFormat(CultureInfo.CurrentCulture, Zone, _unused).Timestamp(moment);
}
