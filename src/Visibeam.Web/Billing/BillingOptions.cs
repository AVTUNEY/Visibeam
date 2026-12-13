namespace Visibeam.Web.Billing;

public sealed class BillingOptions
{
    public const string Section = "Billing";
    public const string Local = "local";

    public string Provider { get; set; } = "";
}
