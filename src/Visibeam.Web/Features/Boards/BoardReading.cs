using System.Collections.Concurrent;
using Visibeam.Domain.Boards;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Boards;

public sealed class BoardReading(
    SiteContexts contexts, ReportRunner runner, BoardPartLoader parts, WorkspaceAccess access, ReportAddress address, string zoneId, SemaphoreSlim turns, CancellationToken closing)
{
    private readonly ConcurrentDictionary<Guid, Lazy<Task<PartData>>> _sites = new();
    private int _unfinished;

    public WorkspaceAccess Access => access;

    public ReportAddress Address => address;

    public bool IsFinished => Volatile.Read(ref _unfinished) == 0;

    public async Task<PartData> LoadAsync(BoardPart part)
    {
        if (part.SiteId is not { } siteId)
        {
            return PartData.Words;
        }

        Interlocked.Increment(ref _unfinished);
        try
        {
            await turns.WaitAsync(closing);
            try
            {
                var place = await _sites.GetOrAdd(siteId, id => new(() => OpenAsync(id))).Value.WaitAsync(closing);
                return place.Problem == PartProblem.None ? await parts.LoadAsync(part, place.Request!, closing) : place;
            }
            finally
            {
                turns.Release();
            }
        }
        catch (AccessChangedException)
        {
            return new(PartProblem.Failed);
        }
        finally
        {
            Interlocked.Decrement(ref _unfinished);
        }
    }

    private async Task<PartData> OpenAsync(Guid siteId)
    {
        var lookup = await runner.TryAsync(async () => new SiteLookup(await contexts.OpenAsync(access, siteId, zoneId, closing)));
        return lookup switch
        {
            null => new(PartProblem.Failed),
            { Context: null } => new(PartProblem.SiteGone),
            { Context: { } context } => new(
                PartProblem.None, await runner.PrepareAsync(context, address.On(Paths.Overview(access.Slug, siteId)), closing)),
        };
    }
}
