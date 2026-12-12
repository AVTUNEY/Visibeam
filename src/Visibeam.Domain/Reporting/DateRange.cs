namespace Visibeam.Domain.Reporting;

public readonly record struct DateRange(DateTimeOffset From, DateTimeOffset Until)
{
    public TimeSpan Length => Until - From;

    public bool IsEmpty => Until <= From;
}
