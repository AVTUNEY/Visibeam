using Visibeam.Storage.Configuration;
using Visibeam.Storage.Signals;

namespace Visibeam.Web.Features.Alerts;

public sealed record AlertsData(IReadOnlyList<AlertRule>? Rules, IReadOnlyList<Alert>? Alerts, IReadOnlyList<SignalMember>? Members, string? ZoneId);
