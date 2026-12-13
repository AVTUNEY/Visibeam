using Visibeam.Domain.Events;
using Visibeam.Domain.Recording;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Recording;
using Visibeam.Ingestion.Sites;

namespace Visibeam.Collector.Recording;

internal sealed class RecorderInvitations(RecorderPasses passes)
{
    public RecorderInvitation? For(CollectedSite site, CollectedEvent view)
    {
        if (site.Recorder is not { IsOn: true } settings || view.Kind != EventKind.View)
        {
            return null;
        }

        var replay = settings.Replay && RecorderSampling.Includes(RecorderPart.Replay, view.SessionKey, view.OccurredAt, settings.ReplayRate);
        var heatmap = settings.Heatmap && RecorderSampling.Includes(RecorderPart.Heatmap, view.SessionKey, view.OccurredAt, settings.HeatmapRate);
        return replay || heatmap
            ? new(
                passes.Seal(new(site.Id, view.Id, view.OccurredAt, replay, heatmap)),
                replay,
                heatmap,
                settings.Masking == MaskingLevel.Strict,
                settings.LongestSeconds,
                settings.LeftOut)
            : null;
    }
}
