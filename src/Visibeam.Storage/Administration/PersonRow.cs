using Visibeam.Domain.Accounts;

namespace Visibeam.Storage.Administration;

public sealed record PersonRow(
    Guid Id,
    string Name,
    string Email,
    InstallationRole Role,
    bool IsDisabled,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastSeenAt,
    bool HasSecondFactor,
    bool RequiresSecondFactor);
