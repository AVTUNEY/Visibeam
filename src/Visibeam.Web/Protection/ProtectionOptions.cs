namespace Visibeam.Web.Protection;

public sealed class ProtectionOptions
{
    public const string Section = "Protection";
    public const int ShortestSecret = 32;

    public string Secret { get; set; } = "";

    internal bool HasSecret => Secret.Length > 0;
}
