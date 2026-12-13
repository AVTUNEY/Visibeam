using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Api;

internal sealed record ApiSite(WorkspaceAccess Access, Site Site)
{
    public Guid Id => Site.Id;
}
