using Visibeam.Storage.Tenancy;

namespace Visibeam.Load.Reports;

internal sealed record ReportQuery(string Name, bool IsShownFirst, Func<TenantSession, CancellationToken, Task> RunAsync);
