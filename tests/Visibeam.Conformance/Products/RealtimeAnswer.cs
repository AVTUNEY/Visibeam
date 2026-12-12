using Visibeam.Analytics.Lists;

namespace Visibeam.Conformance.Products;

public sealed record RealtimeAnswer(
    long Views, long Visitors, long Events, long Countries, long Feed, IReadOnlyDictionary<ListKind, IReadOnlyList<ListRow>> Lists);
