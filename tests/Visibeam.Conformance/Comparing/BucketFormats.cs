using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Comparing;

public sealed class BucketFormats
{
    public string Reference { get; set; } = "";

    public Dictionary<BucketUnit, string> Labels { get; set; } = [];
}
