using Visibeam.Ingestion.Identity;

namespace Visibeam.Ingestion;

public sealed class CollectionOptions
{
    public const string Section = "Collection";

    public string Path { get; set; } = "/api/collect";

    public int PreflightMaxAge { get; set; } = 86_400;

    public string Secret { get; set; } = "";

    public SaltRotation SaltRotation { get; set; } = SaltRotation.Monthly;

    public bool AllowClientSalt { get; set; }

    public bool AcceptServerSideFields { get; set; }

    public bool FilterBots { get; set; } = true;

    public bool RemoveTrailingSlash { get; set; }

    public string? GeoDatabasePath { get; set; }

    public string[] BlockedNetworks { get; set; } = [];

    public string[] TrustedProxies { get; set; } = ["127.0.0.0/8", "::1/128", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "fc00::/7"];

    public string? ClientAddressHeader { get; set; }

    public bool AcceptPlaceHeaders { get; set; }

    public int QueueCapacity { get; set; } = 20_000;

    public int ErrorsPerMinute { get; set; } = 120;

    public int MaxBatchSize { get; set; } = 1_000;

    public int Writers { get; set; } = 2;

    public string SpoolDirectory { get; set; } = "spool";

    public long MaxSpoolBytes { get; set; } = 2L * 1024 * 1024 * 1024;
}
