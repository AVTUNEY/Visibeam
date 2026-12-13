using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Api.Contracts;

internal sealed record WorkspaceDetails(Guid Id, string Name, string Slug, bool MayChange)
{
    public static WorkspaceDetails Of(WorkspaceAccess access) => new(access.WorkspaceId, access.Name, access.Slug, access.CanManageSites);
}
