using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Erasing;

internal sealed record ErasureTarget(WorkspaceAccess Access, Guid SiteId, DateTime? ResetRequestedAt, DateTime? DeletedAt, DateTime? KeptFrom = null)
{
    public DateTime Until => KeptFrom ?? (DeletedAt is null ? ResetRequestedAt!.Value : DateTime.MaxValue);
}
