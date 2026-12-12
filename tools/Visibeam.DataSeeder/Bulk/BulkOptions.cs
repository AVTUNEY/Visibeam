namespace Visibeam.DataSeeder.Bulk;

internal sealed record BulkOptions(long Events, int Months, int Seed, DateTimeOffset Until, int Workers);
