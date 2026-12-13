namespace Visibeam.DataSeeder.Demo;

internal sealed record DemoError(string Name, string Message, string? Stack, string Area, bool IsHandled = false, int FirstDay = int.MaxValue, int LastDay = 0)
{
    public bool HappensOn(int daysBeforeEnd) => daysBeforeEnd <= FirstDay && daysBeforeEnd >= LastDay;
}
