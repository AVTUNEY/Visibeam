namespace Visibeam.Domain.Networks;

public static class PrivateNetworks
{
    public static IReadOnlyList<string> All { get; } = ["127.0.0.0/8", "::1/128", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "fc00::/7"];

    public static IReadOnlyList<string> OrChosen(string[] chosen) => chosen.Length == 0 ? All : chosen;
}
