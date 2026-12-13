using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;

namespace Visibeam.Analytics.Alerts;

public sealed record AlertReading(DateRange Window, double? Value, NormalRange? Normal, bool Fires);
