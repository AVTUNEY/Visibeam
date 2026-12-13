using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Components.Formatting;

namespace Visibeam.Web.Resources;

public static class ReportFormats
{
    public static ReportFormat In(TimeZoneInfo zone, IStringLocalizer<Text> text) => new(
        CultureInfo.CurrentCulture,
        zone,
        new(text["UnitHour"], text["UnitMinute"], text["UnitSecond"], text["UnitThousand"], text["UnitMillion"], text["UnitBillion"], text["UnitPoints"]));
}
