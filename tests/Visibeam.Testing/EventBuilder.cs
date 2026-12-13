using Visibeam.Domain.Events;
using Visibeam.Ingestion.Events;

namespace Visibeam.Testing;

public sealed class EventBuilder(TestTenant tenant)
{
    public static readonly DateTimeOffset Start = new(2026, 3, 10, 10, 0, 0, TimeSpan.Zero);

    public CollectedEvent View(int minute, Guid? session = null, string path = "/", string? distinctId = null) =>
        Create(EventKind.View, minute, session, path, distinctId);

    public CollectedEvent Custom(int minute, string name, Guid? session = null) =>
        Create(EventKind.Custom, minute, session, "/", null) with { Name = name };

    public CollectedEvent Identify(int minute, string distinctId, Guid? session = null, params EventProperty[] properties) =>
        Create(EventKind.Identify, minute, session, "/", distinctId) with { Properties = properties };

    public CollectedEvent Vitals(int minute, WebVitals vitals, Guid? session = null, string path = "/") =>
        Create(EventKind.Vitals, minute, session, path, null) with { Vitals = vitals };

    public CollectedEvent Error(int minute, string message, Guid? session = null, string path = "/", Guid? issue = null) =>
        Create(EventKind.Error, minute, session, path, null) with
        {
            Error = new() { IssueId = issue ?? IssueId(message), Name = "TypeError", Message = message },
        };

    public static Guid IssueId(string message) => new(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(message)).AsSpan(0, 16));

    private CollectedEvent Create(EventKind kind, int minute, Guid? session, string path, string? distinctId) => new()
    {
        Id = Guid.CreateVersion7(),
        WorkspaceId = tenant.Access.WorkspaceId,
        SiteId = tenant.SiteId,
        Kind = kind,
        OccurredAt = Start.AddMinutes(minute),
        SessionKey = session ?? tenant.SiteId,
        DistinctId = distinctId,
        Visitor = new VisitorDetails { Browser = "Chrome", Country = "GE" },
        Page = new PageDetails { Path = path, Hostname = "shop.example" },
    };
}
