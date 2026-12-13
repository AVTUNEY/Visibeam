using Visibeam.Domain.Workspaces;

namespace Visibeam.Storage.Workspaces;

public sealed record InvitationOffer(string Workspace, WorkspaceRole Role);
