using Visibeam.Domain.Sites;

namespace Visibeam.Storage.Administration;

public sealed record SiteRow(Guid Id, string Name, string Domain, SiteKind Kind, string Workspace, DateTimeOffset CreatedAt);
