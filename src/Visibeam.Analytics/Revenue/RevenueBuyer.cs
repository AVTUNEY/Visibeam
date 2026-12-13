using Visibeam.Analytics.Sessions;

namespace Visibeam.Analytics.Revenue;

public sealed record RevenueBuyer(Guid SessionId, SessionVisitor Visitor, decimal Sum, long Orders, DateTimeOffset LastOrderAt);
