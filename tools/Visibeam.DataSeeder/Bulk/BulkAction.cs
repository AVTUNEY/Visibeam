namespace Visibeam.DataSeeder.Bulk;

internal sealed record BulkAction(string Name, string? TextKey = null, string? TextValue = null, string? NumberKey = null, bool IsPurchase = false);
