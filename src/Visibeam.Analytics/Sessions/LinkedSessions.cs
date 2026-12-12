namespace Visibeam.Analytics.Sessions;

public sealed record LinkedSessions(IReadOnlyList<LinkedSession> Rows, long Total);
