namespace Visibeam.Web.Hosting;

public sealed class ProxyOptions
{
    public const string Section = "Proxy";

    public string[] Trusted { get; set; } = [];
}
