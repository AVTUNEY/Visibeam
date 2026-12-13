namespace Visibeam.Analytics.Errors;

public sealed record IssueList(IReadOnlyList<IssueRow> Rows, long Total);
