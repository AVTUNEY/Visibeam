namespace Visibeam.DataSeeder.Bulk;

internal sealed record BulkSite(Guid Id, Guid WorkspaceId, string Name, string Domain, double Share, int Pages);
