using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Audiences;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Events;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Administration;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Branding;
using Visibeam.Storage.Moving;
using Visibeam.Storage.Plans;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Visitors;
using Visibeam.Storage.Workspaces;
using Visibeam.Web.Features.Journeys;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Retention;
using Visibeam.Web.Features.SavedReports;
using Visibeam.Web.Hosting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Tests;

public sealed partial class TextTests
{
    private static readonly ResourceManager _texts = new("Visibeam.Web.Resources.Text", typeof(Text).Assembly);
    private static readonly Dictionary<string, string> _english = Load(CultureInfo.InvariantCulture);

    public static TheoryData<string> Translations() => [.. Languages.All.Skip(1).Select(static culture => culture.Name)];

    [Theory]
    [MemberData(nameof(Translations))]
    public void EveryLanguage_IsCompleteAndKeepsThePlaceholders(string language)
    {
        var translated = Load(CultureInfo.GetCultureInfo(language));

        Assert.Equal(_english.Keys.Order(), translated.Keys.Order());
        Assert.DoesNotContain(_english.Keys, key => Placeholders(_english[key]) != Placeholders(translated[key]));
        Assert.DoesNotContain(translated, static text => string.IsNullOrWhiteSpace(text.Value));
    }

    [Fact]
    public void EveryTextNamedByCode_Exists()
    {
        string[] names =
        [
            .. Enum.GetNames<RangePreset>().Select(static name => $"Range{name}"),
            .. Enum.GetNames<ComparisonKind>().Select(static name => $"Compare{name}"),
            .. Enum.GetNames<FilterField>().Select(static name => $"Field{name}"),
            .. Enum.GetNames<FilterOperator>(),
            .. Enum.GetNames<HeadlineMetric>(),
            .. Enum.GetNames<ListKind>(),
            .. Enum.GetNames<WorkspaceRole>().Select(static name => $"Role{name}"),
            .. Enum.GetNames<WorkspaceRight>().Select(static name => $"Right{name}"),
            .. Enum.GetNames<InstallationRole>().Select(static name => $"Installation{name}"),
            .. Enum.GetNames<WorkspaceCreation>().Select(static name => $"Creation{name}"),
            .. Enum.GetNames<InvitationLifetime>().Select(static name => $"Lifetime{name}"),
            .. Enum.GetNames<AuditAction>().Select(static name => $"Audit{name}"),
            .. Enum.GetNames<WorkspaceProblem>().Skip(1).Select(static name => $"Workspace{name}"),
            .. Enum.GetNames<AdministrationProblem>().Skip(1).Select(static name => $"Administration{name}"),
            .. Enum.GetNames<MoveProblem>().Skip(1).Select(static name => $"Move{name}"),
            .. Enum.GetNames<PlanProblem>().Skip(1).Select(static name => $"Plan{name}"), .. Enum.GetNames<BrandProblem>().Skip(1).Select(static name => $"Brand{name}"),
            .. Enum.GetNames<VisitorProblem>().Skip(1).Select(static name => $"Visitor{name}"),
            .. Enum.GetNames<PastDueRule>().Select(static name => $"PastDue{name}"),
            .. Enum.GetNames<UsageLevel>().Skip(1).Select(static name => $"Usage{name}"),
            .. Enum.GetNames<CohortActionKind>().SelectMany(static name => new[] { $"Action{name}", $"Action{name}Words", $"Action{name}Value" }),
            .. Enum.GetNames<AudienceKind>().SelectMany(static name => new[] { name, $"{name}s", $"{name}sHelp", $"No{name}s", $"New{name}", $"Edit{name}", $"{name}Filters" }),
            .. Enum.GetNames<AudienceProblem>().Where(static name => name != nameof(AudienceProblem.None)).Select(static name => $"Audience{name}"),
            .. Enum.GetValues<Channel>().Where(static channel => channel != Channel.Unknown).Select(static channel => $"Channel{channel}"),
            .. Enum.GetValues<SetupProblem>().Where(static problem => problem is not (SetupProblem.None or SetupProblem.AlreadyCompleted)).Select(static problem => $"Setup{problem}"),
            .. SiteSection.All.Select(static section => section.TextKey),
            .. Enum.GetNames<SavedReportKind>().SelectMany(static name => new[] { $"{name}s", $"{name}sHelp", $"No{name}s", $"No{name}sHelp", $"New{name}", $"Edit{name}", $"All{name}s", $"Delete{name}Help" }),
            .. Enum.GetNames<SavedReportProblem>().Where(static name => name != nameof(SavedReportProblem.None)).Select(static name => $"SavedReport{name}"),
            .. Enum.GetNames<CohortActionKind>().SelectMany(static name => new[] { $"StepKind{name}", $"Step{name}", $"Step{name}Hint", $"Step{name}Wrong" }),
            .. Enum.GetNames<WindowUnit>().Select(static name => $"Window{name}"),
            .. Enum.GetNames<JourneyView>().Select(static name => $"JourneyView{name}"),
            .. Enum.GetNames<RetentionFigure>().Select(static name => $"Retention{name}"),
        ];

        Assert.Empty(names.Except(_english.Keys));
    }

    [Theory]
    [InlineData("en", "Germany")]
    [InlineData("ka", "გერმანია")]
    [InlineData("fr", "Germany")]
    public void Countries_AreNamedInTheViewersLanguage(string language, string expected)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        try
        {
            Assert.Equal(expected, LocalNames.Current.Regions["DE"]);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    private static Dictionary<string, string> Load(CultureInfo culture) =>
        _texts.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>().ToDictionary(static entry => (string)entry.Key, static entry => (string)entry.Value!, StringComparer.Ordinal);

    private static string Placeholders(string text) => string.Concat(Placeholder().Matches(text).Select(static match => match.Value).Order());

    [GeneratedRegex(@"\{\d\}")]
    private static partial Regex Placeholder();
}
