using System.Net;

namespace Visibeam.DataSeeder.Demo;

internal sealed class DemoVisitor(IPAddress address, DemoClient client, string screen, DemoPlace place)
{
    public IPAddress Address => address;

    public DemoClient Client => client;

    public string Screen => screen;

    public DemoPlace Place => place;

    public string? Identity { get; set; }
}
