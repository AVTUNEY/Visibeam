namespace Visibeam.DataSeeder.Bulk;

internal sealed record BulkWorkspace(Guid Id, string Name, string Slug, IReadOnlyList<BulkSite> Sites);
