using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Visibeam.Storage.Configuration;

public sealed class ConfigurationContext(DbContextOptions<ConfigurationContext> options) : DbContext(options)
{
    public DbSet<Installation> Installations => Set<Installation>();

    public DbSet<Person> People => Set<Person>();

    public DbSet<SignInSession> SignInSessions => Set<SignInSession>();

    public DbSet<Workspace> Workspaces => Set<Workspace>();

    public DbSet<Membership> Memberships => Set<Membership>();

    public DbSet<Site> Sites => Set<Site>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Installation>().ToTable("installation");
        modelBuilder.Entity<Person>().ToTable("people");
        modelBuilder.Entity<SignInSession>().ToTable("sign_in_sessions");
        modelBuilder.Entity<Workspace>().ToTable("workspaces");
        modelBuilder.Entity<Membership>().ToTable("memberships").HasKey(static membership => new { membership.WorkspaceId, membership.PersonId });
        modelBuilder.Entity<Site>().ToTable("sites");
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(static entity => entity.GetProperties()))
        {
            property.SetColumnName(SnakeCase(property.Name));
            property.ValueGenerated = ValueGenerated.Never;
        }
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
