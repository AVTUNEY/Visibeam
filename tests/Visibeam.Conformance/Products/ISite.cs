using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance.Products;

public interface ISite
{
    Task<Delivery> SendAsync(TrafficEvent item, CancellationToken cancellationToken);

    Task<ReportAnswer> ReadAsync(ReportRequest request, CancellationToken cancellationToken);
}
