namespace Visibeam.Domain.Branding;

public sealed class BrandingOptions
{
    public const string Section = "Branding";

    public string ProductName { get; init; } = "Visibeam";

    public string Domain { get; init; } = "visibeam.local";

    public string LogoPath { get; init; } = "/brand/mark.svg";

    public string TrackerGlobal { get; init; } = "visibeam";

    public string TrackerFile { get; init; } = "beam.js";
}
