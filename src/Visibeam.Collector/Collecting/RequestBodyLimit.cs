using Microsoft.AspNetCore.Http.Metadata;

namespace Visibeam.Collector.Collecting;

internal sealed class RequestBodyLimit(long bytes) : IRequestSizeLimitMetadata
{
    public long? MaxRequestBodySize => bytes;
}
