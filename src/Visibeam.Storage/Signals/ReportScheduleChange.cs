using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Signals;

public sealed record ReportScheduleChange(ReportSchedule? Schedule, SignalProblem Problem);
