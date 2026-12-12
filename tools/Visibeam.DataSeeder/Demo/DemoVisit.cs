namespace Visibeam.DataSeeder.Demo;

internal sealed record DemoVisit(Random Random, DemoVisitor Visitor, DateOnly Day, int DaysBeforeEnd);
