using Visibeam.Domain.Signals;

namespace Visibeam.Web.Api.Contracts;

internal sealed record AlertTrialPeriod(Period Period, double? Value, NormalRange? Normal);
