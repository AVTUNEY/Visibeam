using Visibeam.Domain.Accounts;

namespace Visibeam.Web.Features.Administration;

public sealed class AdministrationForm
{
    public string? Name { get; set; }

    public string? Email { get; set; }

    public string? Role { get; set; }

    public string? Plan { get; set; }

    public bool PasswordSignIn { get; set; }

    public bool RequiresSecondFactor { get; set; }

    public string? Creation { get; set; }

    internal InstallationRole ChosenRole => Enum.TryParse<InstallationRole>(Role, out var role) ? role : default;

    internal WorkspaceCreation ChosenCreation => Enum.TryParse<WorkspaceCreation>(Creation, out var creation) ? creation : default;
}
