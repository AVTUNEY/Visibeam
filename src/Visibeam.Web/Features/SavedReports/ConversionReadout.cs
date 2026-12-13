namespace Visibeam.Web.Features.SavedReports;

internal sealed record ConversionReadout(string Label, string Value, string Change, bool Rose, string? Before, string? Href, bool IsCurrent);
