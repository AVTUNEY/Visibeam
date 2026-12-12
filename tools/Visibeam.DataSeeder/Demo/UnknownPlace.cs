using System.Net;
using Visibeam.Ingestion.Enrichment;

namespace Visibeam.DataSeeder.Demo;

internal sealed class UnknownPlace : IPlaceFinder
{
    public Place Find(IPAddress address) => Place.Unknown;
}
