namespace Visibeam.Client;

public sealed class VisibeamClientOptions
{
    public required Uri Address { get; init; }

    public required string Key { get; init; }

    public int MostAttempts { get; init; } = 4;

    public TimeSpan LongestWait { get; init; } = TimeSpan.FromMinutes(1);

    public TimeProvider Clock { get; init; } = TimeProvider.System;
}
