namespace Visibeam.Storage.Administration;

public sealed record WorkspaceRow(Guid Id, string Name, string Slug, DateTimeOffset CreatedAt, IReadOnlyList<string> Owners, int Members, int Sites, bool RequiresSecondFactor);
