namespace Visibeam.Analytics.Errors;

public sealed record IssueRow(Issue Issue, long Occurrences, long Visits);
