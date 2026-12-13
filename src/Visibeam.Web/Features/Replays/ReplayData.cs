using Visibeam.Analytics.Recording;

namespace Visibeam.Web.Features.Replays;

public sealed record ReplayData
{
    public bool IsMissing { get; init; }

    public RecordingRow? Recording { get; init; }

    public IReadOnlyList<VisitMoment>? Moments { get; init; }
}
