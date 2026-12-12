namespace Visibeam.DataSeeder.Demo;

internal sealed record Product(string Slug, string Name, string Category, decimal Price)
{
    public DemoPage Page => new($"/{Category}/{Slug}", $"{Name} | Saba Ceramics");
}
