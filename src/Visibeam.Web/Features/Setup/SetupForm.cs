using Visibeam.Storage.Accounts;

namespace Visibeam.Web.Features.Setup;

public sealed class SetupForm
{
    public string? Code { get; set; }

    public string? Email { get; set; }

    public string? Name { get; set; }

    public string? Workspace { get; set; }

    public string? Password { get; set; }

    internal SetupRequest ToRequest() => new(Code ?? "", Email ?? "", Name ?? "", Password ?? "", Workspace ?? "");
}
