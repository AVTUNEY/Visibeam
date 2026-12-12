using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Erasing;

internal sealed record ErasureTarget(WorkspaceAccess Access, Guid SiteId, DateTime? ResetRequestedAt, DateTime? DeletedAt)
{
    public DateTime Until => DeletedAt is null ? ResetRequestedAt!.Value : DateTime.MaxValue;
}
