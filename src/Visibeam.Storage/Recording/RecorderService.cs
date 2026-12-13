using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Recording;

public sealed class RecorderService(TenantSessions sessions, TimeProvider clock)
{
    public async Task<RecorderSettings> FindAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var recorder = await session.Configuration.SiteRecorders.AsNoTracking().SingleOrDefaultAsync(item => item.SiteId == siteId, cancellationToken);
        return recorder?.ToSettings() ?? RecorderSettings.Off;
    }

    public async Task<RecorderProblem> ChangeAsync(WorkspaceAccess access, Guid siteId, RecorderSettings settings, CancellationToken cancellationToken)
    {
        var problem = access.CanManageSites ? Check(settings) : RecorderProblem.NotAllowed;
        if (problem != RecorderProblem.None)
        {
            return problem;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (!await session.Configuration.Sites.AnyAsync(site => site.Id == siteId && site.Kind == SiteKind.Website, cancellationToken))
        {
            return RecorderProblem.NotFound;
        }

        var recorders = session.Configuration.SiteRecorders;
        var recorder = await recorders.SingleOrDefaultAsync(item => item.SiteId == siteId, cancellationToken)
            ?? recorders.Add(new() { SiteId = siteId, WorkspaceId = access.WorkspaceId }).Entity;
        Copy(settings, recorder);
        recorder.ChangedAt = clock.GetUtcNow();
        await session.CommitAsync(cancellationToken);
        return RecorderProblem.None;
    }

    private static RecorderProblem Check(RecorderSettings settings)
    {
        if (!IsRate(settings.ReplayRate) || !IsRate(settings.HeatmapRate))
        {
            return RecorderProblem.InvalidRate;
        }

        if (settings.LongestSeconds is < RecorderLimits.ShortestRecording or > RecorderLimits.LongestRecording)
        {
            return RecorderProblem.InvalidLength;
        }

        return settings.KeepDays is < 1 or > RecorderLimits.MostDays
            ? RecorderProblem.InvalidDays
            : LeftOutSelector.Read(settings.LeftOut) is null ? RecorderProblem.InvalidSelector : RecorderProblem.None;
    }

    private static bool IsRate(int rate) => rate is >= RecorderLimits.LeastRate and <= RecorderLimits.MostRate;

    private static void Copy(RecorderSettings settings, SiteRecorder recorder)
    {
        recorder.Replay = settings.Replay;
        recorder.Heatmap = settings.Heatmap;
        recorder.ReplayRate = (short)settings.ReplayRate;
        recorder.HeatmapRate = (short)settings.HeatmapRate;
        recorder.Masking = settings.Masking == MaskingLevel.Moderate ? MaskingLevel.Moderate : MaskingLevel.Strict;
        recorder.LongestSeconds = settings.LongestSeconds;
        recorder.LeftOut = LeftOutSelector.Read(settings.LeftOut)!;
        recorder.KeepDays = (short)settings.KeepDays;
    }
}
