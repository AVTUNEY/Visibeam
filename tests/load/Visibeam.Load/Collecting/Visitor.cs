namespace Visibeam.Load.Collecting;

internal sealed class Visitor(Guid site, string address, string userAgent, int remainingEvents)
{
    public Guid Site => site;

    public string Address => address;

    public string UserAgent => userAgent;

    public bool IsNew { get; private set; } = true;

    public bool IsDone => remainingEvents <= 0;

    public bool TakeEvent()
    {
        var wasNew = IsNew;
        IsNew = false;
        remainingEvents--;
        return wasNew;
    }
}
