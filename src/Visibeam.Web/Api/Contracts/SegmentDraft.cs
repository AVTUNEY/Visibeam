using Visibeam.Web.Api.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record SegmentDraft(string Name, IReadOnlyList<string>? Filters = null, IReadOnlyList<string>? Properties = null, bool MatchAny = false);
