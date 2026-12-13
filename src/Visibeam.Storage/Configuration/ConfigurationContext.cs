using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Visibeam.Domain.Audiences;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Boards;

namespace Visibeam.Storage.Configuration;

public sealed class ConfigurationContext(DbContextOptions<ConfigurationContext> options) : DbContext(options)
{
    public DbSet<Installation> Installations => Set<Installation>();

    public DbSet<Person> People => Set<Person>();

    public DbSet<SignInSession> SignInSessions => Set<SignInSession>();

    public DbSet<Workspace> Workspaces => Set<Workspace>();

    public DbSet<Membership> Memberships => Set<Membership>();

    public DbSet<Site> Sites => Set<Site>();

    public DbSet<SiteRecorder> SiteRecorders => Set<SiteRecorder>();

    public DbSet<Audience> Audiences => Set<Audience>();

    public DbSet<SavedReport> SavedReports => Set<SavedReport>();

    public DbSet<Annotation> Annotations => Set<Annotation>();

    public DbSet<Share> Shares => Set<Share>();

    public DbSet<Board> Boards => Set<Board>();

    public DbSet<AlertRule> AlertRules => Set<AlertRule>();

    public DbSet<Alert> Alerts => Set<Alert>();

    public DbSet<ReportSchedule> ReportSchedules => Set<ReportSchedule>();

    public DbSet<ReportDelivery> ReportDeliveries => Set<ReportDelivery>();

    public DbSet<PasswordLink> PasswordLinks => Set<PasswordLink>();

    public DbSet<Invitation> Invitations => Set<Invitation>();

    public DbSet<RefusedInvitation> RefusedInvitations => Set<RefusedInvitation>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<StoredPlan> Plans => Set<StoredPlan>();

    public DbSet<WorkspaceBilling> Billing => Set<WorkspaceBilling>();

    public DbSet<WorkspaceBrand> Brands => Set<WorkspaceBrand>();
    public DbSet<SecondFactor> SecondFactors => Set<SecondFactor>();

    public DbSet<BackupCode> BackupCodes => Set<BackupCode>();

    public DbSet<SignInChallenge> SignInChallenges => Set<SignInChallenge>();

    public DbSet<ProviderLink> ProviderLinks => Set<ProviderLink>();

    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();

    public DbSet<ApiKeyWorkspace> ApiKeyWorkspaces => Set<ApiKeyWorkspace>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        MapAccounts(modelBuilder);
        modelBuilder.Entity<Installation>().ToTable("installation");
        modelBuilder.Entity<Workspace>().ToTable("workspaces");
        modelBuilder.Entity<Membership>().ToTable("memberships").HasKey(static membership => new { membership.WorkspaceId, membership.PersonId });
        modelBuilder.Entity<Site>().ToTable("sites").HasQueryFilter(static site => site.DeletedAt == null);
        modelBuilder.Entity<SiteRecorder>().ToTable("site_recorders").HasKey(static recorder => recorder.SiteId);
        modelBuilder.Entity<Annotation>().ToTable("annotations");
        modelBuilder.Entity<RefusedInvitation>().ToTable("refused_invitations").HasKey(static refused => new { refused.InvitationId, refused.PersonId });
        modelBuilder.Entity<Share>().ToTable("shares").Property(static share => share.Theme).HasConversion<string>();
        modelBuilder.Entity<AlertRule>().ToTable("alert_rules").Ignore(static rule => rule.Condition);
        modelBuilder.Entity<Alert>().ToTable("alerts").Ignore(static alert => alert.Condition);
        modelBuilder.Entity<ReportSchedule>().ToTable("report_schedules");
        modelBuilder.Entity<ReportDelivery>().ToTable("report_deliveries");
        modelBuilder.Entity<Invitation>().ToTable("invitations");
        modelBuilder.Entity<AuditEntry>().ToTable("audit_entries");
        modelBuilder.Entity<StoredPlan>().ToTable("plans").HasKey(static plan => plan.Code);
        modelBuilder.Entity<WorkspaceBilling>().ToTable("workspace_billing").HasKey(static billing => billing.WorkspaceId);
        modelBuilder.Entity<WorkspaceBrand>().ToTable("workspace_brands").HasKey(static brand => brand.WorkspaceId);
        var audience = modelBuilder.Entity<Audience>().ToTable("audiences");
        audience.Property(static item => item.Definition).HasColumnType("jsonb").HasConversion(
            static definition => JsonSerializer.Serialize(definition, JsonSerializerOptions.Web),
            static json => JsonSerializer.Deserialize<AudienceDefinition>(json, JsonSerializerOptions.Web)!);
        var report = modelBuilder.Entity<SavedReport>().ToTable("saved_reports");
        report.Property(static item => item.Definition).HasColumnType("jsonb").HasConversion(
            static definition => JsonSerializer.Serialize(definition, JsonSerializerOptions.Web),
            static json => JsonSerializer.Deserialize<SavedReportDefinition>(json, JsonSerializerOptions.Web)!);
        var board = modelBuilder.Entity<Board>().ToTable("boards");
        board.Property(static item => item.UpdatedAt).IsConcurrencyToken();
        board.Property(static item => item.Layout).HasColumnType("jsonb").HasConversion(
            static layout => JsonSerializer.Serialize(layout, JsonSerializerOptions.Web),
            static json => JsonSerializer.Deserialize<BoardLayout>(json, JsonSerializerOptions.Web)!);
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(static entity => entity.GetProperties()))
        {
            property.SetColumnName(SnakeCase(property.Name));
            property.ValueGenerated = ValueGenerated.Never;
        }
    }

    private static void MapAccounts(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Person>().ToTable("people");
        modelBuilder.Entity<SignInSession>().ToTable("sign_in_sessions");
        modelBuilder.Entity<PasswordLink>().ToTable("password_links");
        modelBuilder.Entity<SecondFactor>().ToTable("second_factors").HasKey(static factor => factor.PersonId);
        modelBuilder.Entity<BackupCode>().ToTable("backup_codes").HasKey(static code => new { code.PersonId, code.CodeHash });
        modelBuilder.Entity<SignInChallenge>().ToTable("sign_in_challenges");
        modelBuilder.Entity<ProviderLink>().ToTable("provider_links").HasKey(static link => new { link.Issuer, link.Subject });
        modelBuilder.Entity<ApiKey>().ToTable("api_keys");
        modelBuilder.Entity<ApiKeyWorkspace>().ToTable("api_key_workspaces").HasKey(static item => new { item.KeyId, item.WorkspaceId });
    }

    private static string SnakeCase(string name)
    {
        var result = new StringBuilder();
        foreach (var character in name)
        {
            if (char.IsUpper(character) && result.Length > 0)
            {
                result.Append('_');
            }

            result.Append(char.ToLowerInvariant(character));
        }

        return result.ToString();
    }
}
