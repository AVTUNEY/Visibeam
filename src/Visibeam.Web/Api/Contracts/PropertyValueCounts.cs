using Visibeam.Analytics.Properties;
using Visibeam.Domain.Events;

namespace Visibeam.Web.Api.Contracts;

internal sealed record PropertyValueCounts(Period Period, string Name, PropertyKind Kind, PropertyBreakdown? Values = null, NumberStatistics? Numbers = null);
