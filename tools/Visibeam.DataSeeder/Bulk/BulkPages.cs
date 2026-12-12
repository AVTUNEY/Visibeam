using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Bulk;

internal sealed class BulkPages(int count)
{
    private const double TailExponent = 1.05;

    private static readonly string[] _sections = ["blog", "docs", "guides", "products", "changelog", "customers"];
    private static readonly string[] _subjects = ["privacy", "reporting", "funnels", "campaigns", "dashboards", "exports", "retention", "pricing"];

    private readonly Weighted<ushort> _pages = new(Enumerable.Range(0, count).Select(static page => ((ushort)page, 1 / Math.Pow(page + 1, TailExponent))));

    public ushort Pick(Random random) => _pages.Pick(random);

    public static string PathOf(int page) =>
        page == 0 ? "/" : $"/{_sections[page % _sections.Length]}/{_subjects[page % _subjects.Length]}-{page}";

    public static string TitleOf(int page) => page == 0
        ? "Home"
        : $"{char.ToUpperInvariant(_subjects[page % _subjects.Length][0])}{_subjects[page % _subjects.Length][1..]}, part {page}";
}
