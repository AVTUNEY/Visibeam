using Visibeam.Domain.Workspaces;

namespace Visibeam.Storage.Workspaces;

public sealed record InvitationRow(Guid Id, WorkspaceRole Role, string CreatedBy, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt);
