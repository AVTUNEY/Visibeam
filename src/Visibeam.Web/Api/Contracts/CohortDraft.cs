using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record CohortDraft(
    string Name, CohortAction Action, string Range, IReadOnlyList<string>? Filters = null, IReadOnlyList<string>? Properties = null, bool MatchAny = false);
