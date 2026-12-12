namespace Visibeam.Analytics.Sessions;

public sealed record SessionRow(
    Guid Id, SessionVisitor Visitor, long Visits, long Views, long Events, DateTimeOffset FirstActivityAt, DateTimeOffset LastActivityAt);
