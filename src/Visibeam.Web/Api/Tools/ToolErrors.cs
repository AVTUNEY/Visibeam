using Visibeam.Analytics.Errors;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Tools;

internal sealed record ToolErrors(Answer<ErrorTotals> Totals, IReadOnlyList<IssueRow> Issues);
