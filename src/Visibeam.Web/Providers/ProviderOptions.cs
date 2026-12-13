using Visibeam.Domain.Accounts;
using Visibeam.Storage.Providers;

namespace Visibeam.Web.Providers;

public sealed class ProviderOptions
{
    public const string Section = "SingleSignOn";
    public const string Scheme = "SingleSignOn";

    public string Name { get; set; } = "";

    public string Issuer { get; set; } = "";

    public string ClientId { get; set; } = "";

    public string ClientSecret { get; set; } = "";

    public IList<string> Domains { get; set; } = [];

    public bool CreatesPeople { get; set; }

    public InstallationRole Role { get; set; } = InstallationRole.Standard;

    public bool IsConfigured => Issuer.Length > 0;

    internal string ShownName => Name.Length > 0 ? Name : Uri.TryCreate(Issuer, UriKind.Absolute, out var address) ? address.Host : Issuer;

    internal ProviderRules Rules => new([.. Domains.Select(static domain => domain.Trim().TrimStart('@'))], CreatesPeople, Role);

    internal string? Problem => this switch
    {
        _ when !Uri.TryCreate(Issuer, UriKind.Absolute, out var address) || (address.Scheme != Uri.UriSchemeHttps && !address.IsLoopback) => $"{nameof(Issuer)} must be an https address.",
        { ClientId.Length: 0 } => $"{nameof(ClientId)} is missing.",
        _ when Domains.All(string.IsNullOrWhiteSpace) => $"{nameof(Domains)} must name at least one email domain.",
        { Role: not (InstallationRole.ViewOnly or InstallationRole.Standard) } => $"{nameof(Role)} must be {InstallationRole.ViewOnly} or {InstallationRole.Standard}.",
        _ => null,
    };
}
