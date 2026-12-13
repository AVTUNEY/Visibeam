namespace Visibeam.Analytics.Errors;

public sealed record OccurrenceList(IReadOnlyList<OccurrenceRow> Rows, long Total);
