using Visibeam.Ingestion.Identity;

namespace Visibeam.Ingestion;

public sealed class CollectionOptions
{
    public const string Section = "Collection";

    public string Secret { get; init; } = "";

    public SaltRotation SaltRotation { get; init; } = SaltRotation.Monthly;

    public bool AllowClientSalt { get; init; }

    public bool AcceptServerSideFields { get; init; }

    public bool FilterBots { get; init; } = true;

    public bool RemoveTrailingSlash { get; init; }

    public string? GeoDatabasePath { get; init; }

    public string[] BlockedNetworks { get; init; } = [];

    public string[] TrustedProxies { get; init; } = ["127.0.0.0/8", "::1/128", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "fc00::/7"];

    public string? ClientAddressHeader { get; init; }

    public int QueueCapacity { get; init; } = 20_000;

    public int MaxBatchSize { get; init; } = 1_000;

    public int Writers { get; init; } = 2;

    public string SpoolDirectory { get; init; } = "spool";

    public long MaxSpoolBytes { get; init; } = 2L * 1024 * 1024 * 1024;
}
