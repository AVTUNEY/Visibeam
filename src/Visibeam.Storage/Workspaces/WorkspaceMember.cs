using Visibeam.Domain.Workspaces;

namespace Visibeam.Storage.Workspaces;

public sealed record WorkspaceMember(Guid PersonId, string Name, string? Email, WorkspaceRole Role, bool IsViewOnlyEverywhere, bool IsDisabled, DateTimeOffset JoinedAt);
