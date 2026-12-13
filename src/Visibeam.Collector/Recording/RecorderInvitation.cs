namespace Visibeam.Collector.Recording;

internal sealed record RecorderInvitation(string Pass, bool Replay, bool Heatmap, bool Strict, int Longest, string LeftOut);
