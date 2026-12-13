using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Boards;

public sealed class BoardReadings(SiteContexts contexts, ReportRunner runner, BoardPartLoader parts)
{
    private const int PartsAtOnce = 4;

    public BoardReading Open(WorkspaceAccess access, ReportAddress address, string zoneId, CancellationToken closing) =>
        new(contexts, runner, parts, access, address, zoneId, new(PartsAtOnce), closing);
}
