using Visibeam.Domain.Accounts;

namespace Visibeam.Storage.Configuration;

public sealed class Person
{
    public Guid Id { get; init; }

    public required string Email { get; set; }

    public required string DisplayName { get; set; }

    public required string PasswordHash { get; set; }

    public bool HasPassword { get; set; } = true;

    public bool RequiresSecondFactor { get; set; }

    public string Theme { get; set; } = "system";

    public string? Culture { get; set; }

    public string? TimeZone { get; set; }

    public short? FirstDayOfWeek { get; set; }

    public string? StandardRange { get; set; }

    public InstallationRole Role { get; set; } = InstallationRole.Standard;

    public DateTimeOffset? DisabledAt { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
}
