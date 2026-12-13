using Visibeam.Analytics.Events;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Tools;

internal sealed record ToolEvents(Answer<EventTotals> Totals, IReadOnlyList<EventName> Names, PropertyOverview? Properties);
