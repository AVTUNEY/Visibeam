using Visibeam.Analytics.Sessions;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Buyer(Guid SessionId, SessionVisitor Visitor, decimal Amount, long Orders, DateTimeOffset LastOrderAt);
