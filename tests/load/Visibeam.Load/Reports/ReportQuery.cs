using Visibeam.Storage.Tenancy;

namespace Visibeam.Load.Reports;

internal sealed record ReportQuery(string Name, bool IsOnFirstView, Func<TenantSession, CancellationToken, Task> RunAsync);
