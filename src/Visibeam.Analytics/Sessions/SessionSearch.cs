namespace Visibeam.Analytics.Sessions;

public sealed record SessionSearch(string Text, IReadOnlyList<string> Countries, IReadOnlyList<string> Devices);
