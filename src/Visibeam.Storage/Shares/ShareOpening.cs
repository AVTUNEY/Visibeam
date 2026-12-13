using Visibeam.Domain.Sharing;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Shares;

public sealed record ShareOpening(Guid ShareId, ShareTheme Theme, IReadOnlyList<string> FrameOrigins, WorkspaceAccess? Access)
{
    public bool NeedsPassword => Access is null;
}
