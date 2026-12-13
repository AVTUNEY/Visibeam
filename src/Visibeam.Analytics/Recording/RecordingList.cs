namespace Visibeam.Analytics.Recording;

public sealed record RecordingList(IReadOnlyList<RecordingRow> Rows, long Total);
