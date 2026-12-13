using Visibeam.Domain.Accounts;

namespace Visibeam.Storage.Accounts;

public sealed record PersonIdentity(
    Guid Id, Guid SessionId, string Email, string DisplayName, string Theme, string? Culture, string? TimeZone, InstallationRole Role, DayOfWeek? FirstDayOfWeek, string? StandardRange);
