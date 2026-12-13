using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Features.SavedReports;

public sealed record SavedReportsData
{
    public IReadOnlyList<SavedReport>? Reports { get; init; }

    public Dictionary<Guid, ConversionTotals?> Totals { get; init; } = [];

    public ConversionData? Shown { get; init; }
}
