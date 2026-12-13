using Visibeam.Domain.Accounts;

namespace Visibeam.Storage.Providers;

public sealed record ProviderRules(IReadOnlyCollection<string> Domains, bool CreatesPeople, InstallationRole Role);
