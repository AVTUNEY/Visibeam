using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public sealed record ReportAddress
{
    private const string RangeKey = "range";
    private const string CompareKey = "compare";
    private const string FieldKey = "f";
    private const string PropertyKey = "p";
    private const string MatchKey = "match";
    private const string BounceKey = "bounces";
    private const string SegmentKey = "segment";
    private const string CohortKey = "cohort";
    private const string Any = "any";
    private const string Hidden = "hidden";
    private const int MostFilters = 20;
    private const int LongestChoice = 520;

    private static readonly string[] _sharedKeys = [RangeKey, CompareKey, FieldKey, PropertyKey, MatchKey, BounceKey, SegmentKey, CohortKey];

    private static readonly (string Code, ComparisonKind Kind)[] _comparisons =
        [("previous", ComparisonKind.PreviousPeriod), ("year", ComparisonKind.YearBefore), ("none", ComparisonKind.None)];

    public static IReadOnlyList<string> ComparisonCodes { get; } = [.. _comparisons.Select(static item => item.Code)];

    public required string Path { get; init; }

    public RangeSelection Range { get; init; } = RangeSelection.Default;

    public RangeSelection? StandardRange { get; init; }

    public ComparisonKind Comparison { get; init; } = ComparisonKind.PreviousPeriod;

    public FilterSet Filters { get; init; } = FilterSet.None;

    public Guid? Segment { get; init; }

    public Guid? Cohort { get; init; }

    public bool AllowsFilters { get; init; } = true;

    public IReadOnlyList<FilterField>? Released { get; init; }

    public SortedDictionary<string, string> Choices { get; init; } = new(StringComparer.Ordinal);

    public bool HasAudience => !Filters.IsEmpty || Segment is not null || Cohort is not null;

    public static ReportAddress Parse(Uri uri, RangeSelection? standardRange = null)
    {
        var query = QueryHelpers.ParseQuery(uri.Query);
        return new()
        {
            Path = uri.AbsolutePath,
            Range = RangeSelection.Parse(query.GetValueOrDefault(RangeKey)) ?? standardRange ?? RangeSelection.Default,
            StandardRange = standardRange,
            Comparison = _comparisons.FirstOrDefault(item => item.Code == query.GetValueOrDefault(CompareKey), _comparisons[0]).Kind,
            Filters = new()
            {
                Fields = [.. query.GetValueOrDefault(FieldKey).Select(FilterCode.Parse).OfType<ReportFilter>().Take(MostFilters)],
                Properties = [.. query.GetValueOrDefault(PropertyKey).Select(PropertyFilterCode.Parse).OfType<PropertyFilter>().Take(MostFilters)],
                MatchAny = query.GetValueOrDefault(MatchKey) == Any,
                ExcludeBounces = query.GetValueOrDefault(BounceKey) == Hidden,
            },
            Segment = Guid.TryParse(query.GetValueOrDefault(SegmentKey), out var segment) ? segment : null,
            Cohort = Guid.TryParse(query.GetValueOrDefault(CohortKey), out var cohort) ? cohort : null,
            Choices = new(
                query.Where(static item => !_sharedKeys.Contains(item.Key) && item.Value.Count == 1 && item.Value[0] is { Length: > 0 and <= LongestChoice })
                    .ToDictionary(static item => item.Key, static item => item.Value[0]!),
                StringComparer.Ordinal),
        };
    }

    public string? Choice(string key) => Choices.GetValueOrDefault(key);

    public T Choice<T>(string key, IReadOnlyList<T> allowed)
        where T : struct, Enum => allowed.FirstOrDefault(value => Code(value) == Choice(key), allowed[0]);

    public int PageChoice(string key) =>
        int.TryParse(Choice(key), NumberStyles.None, CultureInfo.InvariantCulture, out var page) && page > 0 ? page : 1;

    public ReportAddress ChoosePage(string key, int page) => Choose(key, page <= 1 ? null : page.ToString(CultureInfo.InvariantCulture));

    public ReportAddress Choose(string key, string? value)
    {
        var choices = new SortedDictionary<string, string>(Choices, StringComparer.Ordinal);
        choices.Remove(key);
        if (!string.IsNullOrEmpty(value))
        {
            choices[key] = value;
        }

        return this with { Choices = choices };
    }

    public ReportAddress Choose<T>(string key, T value, IReadOnlyList<T> allowed)
        where T : struct, Enum => Choose(key, EqualityComparer<T>.Default.Equals(value, allowed[0]) ? null : Code(value));

    public ReportAddress On(string path) => this with { Path = path, Choices = new(StringComparer.Ordinal) };

    public bool Shows(FilterField field) => Released is not { } released || released.Contains(field);

    public string? UrlOf(ReportFilter filter) => AllowsFilters && Shows(filter.Field) ? With(filter).Url : null;

    public string? NarrowUrl(FilterField field, string value, string? country) => AllowsFilters && Shows(field) ? Narrow(field, value, country).Url : null;

    public ReportAddress With(ReportFilter filter) => Filters.Fields.Any(existing => IsSame(existing, filter))
        ? this
        : this with { Filters = Filters with { Fields = [.. Filters.Fields, filter] } };

    public ReportAddress With(PropertyFilter filter) => Filters.Properties.Contains(filter)
        ? this
        : this with { Filters = Filters with { Properties = [.. Filters.Properties, filter] } };

    public ReportAddress Replace(ReportFilter earlier, ReportFilter later) => this with
    {
        Filters = Filters with { Fields = [.. Filters.Fields.Select(filter => IsSame(filter, earlier) ? later : filter).DistinctBy(FilterCode.Format)] },
    };

    public ReportAddress Replace(PropertyFilter earlier, PropertyFilter later) => this with
    {
        Filters = Filters with { Properties = [.. Filters.Properties.Select(filter => filter == earlier ? later : filter).Distinct()] },
    };

    public ReportAddress Without(ReportFilter filter) =>
        this with { Filters = Filters with { Fields = [.. Filters.Fields.Where(existing => !IsSame(existing, filter))] } };

    public ReportAddress Without(PropertyFilter filter) =>
        this with { Filters = Filters with { Properties = [.. Filters.Properties.Where(existing => existing != filter)] } };

    public ReportAddress WithoutAudience() => this with { Filters = FilterSet.None, Segment = null, Cohort = null };

    public string Url
    {
        get
        {
            List<KeyValuePair<string, string?>> query = [];
            AddUnless(query, RangeKey, Range.Code, StandardRange is null ? RangeSelection.Default.Code : "");
            AddUnless(query, CompareKey, _comparisons.First(item => item.Kind == Comparison).Code, _comparisons[0].Code);
            query.AddRange(Filters.Fields.Select(static filter => KeyValuePair.Create(FieldKey, (string?)FilterCode.Format(filter))));
            query.AddRange(Filters.Properties.Select(static filter => KeyValuePair.Create(PropertyKey, (string?)PropertyFilterCode.Format(filter))));
            AddUnless(query, MatchKey, Filters.MatchAny ? Any : "", "");
            AddUnless(query, BounceKey, Filters.ExcludeBounces ? Hidden : "", "");
            AddUnless(query, SegmentKey, Segment?.ToString() ?? "", "");
            AddUnless(query, CohortKey, Cohort?.ToString() ?? "", "");
            query.AddRange(Choices.Select(static choice => KeyValuePair.Create(choice.Key, (string?)choice.Value)));
            return QueryHelpers.AddQueryString(Path, query);
        }
    }

    private static bool IsSame(ReportFilter one, ReportFilter other) => FilterCode.Format(one) == FilterCode.Format(other);

    private ReportAddress Narrow(FilterField field, string value, string? country)
    {
        var narrowed = With(new ReportFilter(field, FilterOperator.Is, [value]));
        return field == FilterField.City && country is not null ? narrowed.With(new ReportFilter(FilterField.Country, FilterOperator.Is, [country])) : narrowed;
    }

    private static void AddUnless(List<KeyValuePair<string, string?>> query, string key, string value, string standard)
    {
        if (value != standard)
        {
            query.Add(new(key, value));
        }
    }

    private static string Code<T>(T value)
        where T : struct, Enum => value.ToString().ToLowerInvariant();
}
