using System.Net;
using Visibeam.Ingestion.Enrichment;

namespace Visibeam.Ingestion.Payloads;

public sealed record RequestOrigin(IPAddress Address, string? UserAgent, Place? EdgePlace = null);
