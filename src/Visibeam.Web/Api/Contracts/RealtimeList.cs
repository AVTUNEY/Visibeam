using Visibeam.Analytics.Lists;

namespace Visibeam.Web.Api.Contracts;

internal sealed record RealtimeList(ListKind Kind, IReadOnlyList<ValueVisitors> Items);
