namespace Visibeam.Client;

public sealed class CollectorOptions
{
    public required Uri Address { get; init; }

    public string Path { get; init; } = "/api/collect";

    public required Guid Site { get; init; }

    public int MostAttempts { get; init; } = 4;

    public TimeSpan LongestWait { get; init; } = TimeSpan.FromMinutes(1);

    public TimeProvider Clock { get; init; } = TimeProvider.System;
}
