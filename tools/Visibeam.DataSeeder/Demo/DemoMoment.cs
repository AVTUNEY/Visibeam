namespace Visibeam.DataSeeder.Demo;

internal sealed record DemoMoment(int DaysBeforeEnd, int Days, double Factor, DemoSource? Source = null)
{
    public bool Covers(int daysBeforeEnd) => daysBeforeEnd <= DaysBeforeEnd && daysBeforeEnd > DaysBeforeEnd - Days;
}
