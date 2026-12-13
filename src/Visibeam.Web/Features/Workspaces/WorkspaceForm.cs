using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Workspaces;

namespace Visibeam.Web.Features.Workspaces;

public sealed class WorkspaceForm
{
    public string? Name { get; set; }

    public string? Role { get; set; }

    public string? Lifetime { get; set; }

    public bool RequiresSecondFactor { get; set; }

    public string? Code { get; set; }

    internal WorkspaceRole ChosenRole => Enum.TryParse<WorkspaceRole>(Role, out var role) ? role : default;

    internal InvitationLifetime ChosenLifetime => Enum.TryParse<InvitationLifetime>(Lifetime, out var lifetime) ? lifetime : InvitationLifetime.Week;
}
