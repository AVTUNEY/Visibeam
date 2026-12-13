namespace Visibeam.Analytics.Recording;

public sealed record VisitMoment(DateTimeOffset At, VisitMomentKind Kind, string Text, Guid? IssueId);
