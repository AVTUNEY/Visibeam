namespace Visibeam.Domain.Events;

public enum EventKind : short
{
    View = 1,
    Custom = 2,
    LinkClick = 3,
    PixelView = 4,
    Identify = 5,
    Vitals = 6,
    Error = 7,
}
