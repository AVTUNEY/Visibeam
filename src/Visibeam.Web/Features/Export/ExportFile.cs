using System.Globalization;
using Microsoft.Net.Http.Headers;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Export;

public static class ExportFile
{
    public const string Csv = "csv";
    public const string Zip = "zip";

    private const string DateFormat = "yyyy-MM-dd";

    public static void Describe(HttpResponse response, ReportRequest request, string name, string extension)
    {
        response.ContentType = extension == Zip ? "application/zip" : "text/csv; charset=utf-8";
        response.Headers.CacheControl = "no-store";
        var disposition = new ContentDispositionHeaderValue("attachment");
        disposition.SetHttpFileName($"{request.Context.Site.Slug ?? request.Context.Site.Domain}-{name}-{Dates(request)}.{extension}");
        response.Headers.ContentDisposition = disposition.ToString();
    }

    private static string Dates(ReportRequest request)
    {
        var zone = request.Context.Zone;
        var first = TimeZoneInfo.ConvertTime(request.Scope.Range.From, zone).ToString(DateFormat, CultureInfo.InvariantCulture);
        var last = TimeZoneInfo.ConvertTime(request.Scope.Range.Until.AddTicks(-1), zone).ToString(DateFormat, CultureInfo.InvariantCulture);
        return first == last ? first : $"{first}-{last}";
    }
}
