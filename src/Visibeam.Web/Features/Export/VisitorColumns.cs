using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Export;

public sealed class VisitorColumns(IStringLocalizer<Text> text)
{
    private readonly ValueNames _names = new(text);

    public IEnumerable<string> Headers =>
    [
        Header("SessionId"), Header("FieldDistinctId"), Header("FieldCountry"), CsvText.Words(text["CodeHeader", text["FieldCountry"]]), Header("FieldRegion"), Header("FieldCity"),
        Header("FieldDevice"), Header("FieldBrowser"), Header("FieldOperatingSystem"),
    ];

    public string Header(string key) => CsvText.Words(text[key]);

    public string Device(string? device) => CsvText.Words(device is null ? "" : _names.Of(FilterField.Device, device));

    public static string Id(Guid id) => CsvText.Words(id.ToString());

    public static string Country(string? code) => CsvText.Words(code is null ? "" : ValueNames.Country(code));

    public IEnumerable<string> Cells(Guid id, SessionVisitor visitor) =>
    [
        Id(id), CsvText.Words(visitor.Identity ?? ""), Country(visitor.Country), CsvText.Words(visitor.Country ?? ""), CsvText.Words(visitor.Region ?? ""),
        CsvText.Words(visitor.City ?? ""), Device(visitor.Device), CsvText.Words(visitor.Browser ?? ""), CsvText.Words(visitor.OperatingSystem ?? ""),
    ];
}
