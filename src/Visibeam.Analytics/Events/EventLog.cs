namespace Visibeam.Analytics.Events;

public sealed record EventLog(IReadOnlyList<EventLogRow> Rows, long Total, bool HasMore);
