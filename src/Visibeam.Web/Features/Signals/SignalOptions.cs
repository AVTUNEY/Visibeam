namespace Visibeam.Web.Features.Signals;

public sealed class SignalOptions
{
    public const string Section = "Signals";

    public bool Enabled { get; set; } = true;

    public int IntervalSeconds { get; set; } = 30;
}
