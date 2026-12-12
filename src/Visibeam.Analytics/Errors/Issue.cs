using Visibeam.Domain.Monitoring;

namespace Visibeam.Analytics.Errors;

public sealed record Issue(
    Guid Id,
    string Name,
    string Message,
    IssueStatus Status,
    DateTimeOffset? ReopenedAt,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt);
