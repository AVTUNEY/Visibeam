using Visibeam.Analytics.Sessions;

namespace Visibeam.Conformance.Products;

public sealed record SessionAnswer(SessionTotals Totals, long Found, IReadOnlyList<SessionRecord> Rows);
