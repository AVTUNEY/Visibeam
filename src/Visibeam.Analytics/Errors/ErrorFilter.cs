using Visibeam.Domain.Monitoring;

namespace Visibeam.Analytics.Errors;

public sealed record ErrorFilter
{
    public static ErrorFilter None { get; } = new();

    public Guid? Issue { get; init; }

    public IssueStatus? Status { get; init; }

    public string? Release { get; init; }

    public string? Environment { get; init; }

    public string? Search { get; init; }
}
