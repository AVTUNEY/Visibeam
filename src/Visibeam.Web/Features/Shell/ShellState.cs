using Visibeam.Storage.Branding;

namespace Visibeam.Web.Features.Shell;

public sealed record ShellState(Guid? WorkspaceId, Brand? Brand, string? Notice, bool IsClosed)
{
    public static ShellState Empty { get; } = new(null, null, null, false);
}
