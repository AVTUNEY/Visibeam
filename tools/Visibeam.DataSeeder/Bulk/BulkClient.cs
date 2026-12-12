namespace Visibeam.DataSeeder.Bulk;

internal sealed record BulkClient(string Browser, string OperatingSystem, string Device, IReadOnlyList<string> Screens);
