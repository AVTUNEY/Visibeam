namespace Visibeam.Analytics.Sessions;

public sealed record SessionPage(IReadOnlyList<SessionRow> Rows, long Total);
