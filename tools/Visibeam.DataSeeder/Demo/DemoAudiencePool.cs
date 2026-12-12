using System.Net;
using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Demo;

internal sealed class DemoAudiencePool(DemoSite site)
{
    private const int Remembered = 4_000;
    private const byte DocumentationNetwork = 198;

    private readonly List<DemoVisitor> _recent = [];

    public DemoVisitor Next(Random random)
    {
        if (_recent.Count > 0 && random.Chance(site.ReturningShare))
        {
            return _recent[random.Next(_recent.Count)];
        }

        var client = site.Clients.Pick(random);
        var address = new IPAddress([DocumentationNetwork, (byte)random.Next(18, 20), (byte)random.Next(256), (byte)random.Next(1, 255)]);
        var visitor = new DemoVisitor(address, client, client.Screens[random.Next(client.Screens.Count)], site.Places.Pick(random));
        if (_recent.Count < Remembered)
        {
            _recent.Add(visitor);
        }
        else
        {
            _recent[random.Next(Remembered)] = visitor;
        }

        return visitor;
    }
}
