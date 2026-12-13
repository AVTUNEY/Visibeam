using Visibeam.Analytics.Alerts;

namespace Visibeam.Web.Features.Alerts;

public sealed record AlertPreview(IReadOnlyList<AlertReading> Fired, int Checked, bool HasEnoughHistory);
