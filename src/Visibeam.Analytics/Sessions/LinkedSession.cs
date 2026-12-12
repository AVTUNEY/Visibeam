namespace Visibeam.Analytics.Sessions;

public sealed record LinkedSession(Guid Id, SessionVisitor Visitor, DateTimeOffset FirstSeenAt, DateTimeOffset LastSeenAt);
