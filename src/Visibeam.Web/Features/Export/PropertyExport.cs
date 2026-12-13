using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Properties;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Properties;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Export;

public sealed class PropertyExport(IStringLocalizer<Text> text)
{
    public async Task WriteAsync(CsvWriter file, TenantSession session, ReportRequest request, PropertySubject subject, CancellationToken cancellationToken)
    {
        var names = await PropertyNamesQuery.RunAsync(session, request.Scope, subject, cancellationToken);
        string[] keys = [.. names.Select(static name => name.Key).Distinct()];
        var hasMore = names.Count == PropertyNamesQuery.MostNames;
        var isEvent = subject.Owner == PropertyOwner.Event;
        string[] known = isEvent ? ["Moment", "SessionId", "EventColumn", "FieldPath"] : ["SessionFirstActivity", "SessionId"];
        string[] more = hasMore ? [text["OtherProperties"]] : [];
        await file.WriteAsync([.. known.Select(key => CsvText.Words(text[key])), .. keys.Concat(more).Select(CsvText.Words)], cancellationToken);
        await foreach (var row in PropertyTableQuery.StreamAsync(session, request.Scope, subject, cancellationToken))
        {
            string[] about = [CsvText.Moment(row.At, request.Context.Zone), VisitorColumns.Id(row.SessionId)];
            string[] place = isEvent ? [CsvText.Words(row.EventName ?? ""), CsvText.Words(row.Path ?? "")] : [];
            var values = row.Properties.ToLookup(static property => property.Key);
            var others = hasMore ? Others(row, keys, request.Context.Zone) : [];
            await file.WriteAsync([.. about, .. place, .. keys.Select(key => Cell([.. values[key]], request.Context.Zone)), .. others], cancellationToken);
        }
    }

    private static string[] Others(PropertyTableRow row, string[] keys, TimeZoneInfo zone)
    {
        var known = keys.ToHashSet(StringComparer.Ordinal);
        var rest = row.Properties.Where(property => !known.Contains(property.Key)).Select(property => $"{property.Key}={Plain(property, zone)}");
        return [CsvText.Words(string.Join("; ", rest))];
    }

    private static string Cell(EventProperty[] values, TimeZoneInfo zone) => values switch
    {
        [{ Kind: PropertyKind.Number, Number: { } number }] => CsvText.Number(number),
        _ => CsvText.Words(string.Join(", ", values.Select(value => Plain(value, zone)))),
    };

    private static string Plain(EventProperty property, TimeZoneInfo zone) => property.Kind switch
    {
        PropertyKind.Number => property.Number is { } number ? CsvText.Number(number) : "",
        PropertyKind.Date => property.Date is { } date ? TimeZoneInfo.ConvertTime(date, zone).ToString(CsvText.MomentFormat, CultureInfo.InvariantCulture) : "",
        PropertyKind.List => PropertyText.Items(property.Text),
        _ => property.Text ?? "",
    };
}
