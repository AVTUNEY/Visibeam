namespace Visibeam.Web.Api;

public sealed class ApiOptions
{
    public const string Section = "Api";

    public int RequestsPerMinute { get; set; } = 300;

    public int RequestsAtOnce { get; set; } = 8;
}
