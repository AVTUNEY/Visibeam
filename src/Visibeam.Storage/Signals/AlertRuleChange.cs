using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Signals;

public sealed record AlertRuleChange(AlertRule? Rule, SignalProblem Problem);
