using System.Net;

namespace Visibeam.Ingestion.Enrichment;

public interface IPlaceFinder
{
    Place Find(IPAddress address);
}
