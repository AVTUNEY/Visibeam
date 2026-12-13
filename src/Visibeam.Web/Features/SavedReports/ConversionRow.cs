namespace Visibeam.Web.Features.SavedReports;

public sealed record ConversionRow(string Value, IReadOnlyList<long> Visitors);
