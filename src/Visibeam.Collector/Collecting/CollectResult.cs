namespace Visibeam.Collector.Collecting;

internal readonly record struct CollectResult(int StatusCode, CollectResponse Response);
