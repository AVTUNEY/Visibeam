namespace Visibeam.Domain.Branding;

public sealed class BrandingOptions
{
    public const string Section = "Branding";

    public string ProductName { get; set; } = "Visibeam";

    public string Domain { get; set; } = "visibeam.local";

    public string LogoPath { get; set; } = "/brand/mark.svg";

    public string TrackerGlobal { get; set; } = "visibeam";

    public string TrackerFile { get; set; } = "beam.js";
}
