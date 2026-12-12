using Visibeam.Storage.Tenancy;

namespace Visibeam.Testing;

public sealed record TestTenant(WorkspaceAccess Access, Guid PersonId, Guid SiteId);
