using Visibeam.Domain.Branding;

namespace Visibeam.Storage.Branding;

public sealed record BrandSettings(
    Guid? Version, bool IsInPlan, bool HasLogo, RgbColor? Accent, string? Domain, string? DomainToken, DateTimeOffset? DomainVerifiedAt, bool UsesDomain);
