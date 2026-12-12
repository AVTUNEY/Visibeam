namespace Visibeam.DataSeeder.Demo;

internal static class DemoSites
{
    public static IReadOnlyList<DemoSite> All { get; } = [ShopSite.Create(), ProductSite.Create(), MagazineSite.Create()];
}
