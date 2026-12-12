namespace Visibeam.Analytics.Changes;

public sealed record ChangeResult(IReadOnlyList<ChangeRow> Rows, long Size);
