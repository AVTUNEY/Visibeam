using Visibeam.Domain.Branding;

namespace Visibeam.Storage.Branding;

public sealed record Brand(Guid Version, string Name, bool HasLogo, AccentShades? Accent, string? Domain);
