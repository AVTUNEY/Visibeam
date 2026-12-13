using System.Text.Json;
using Visibeam.Domain.Events;
using Visibeam.Domain.Monitoring;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Tests.Monitoring;

public sealed class ErrorReportTests
{
    [Fact]
    public void Create_ReadsAnErrorWithoutItsSecrets()
    {
        var collected = TestEvents.Accepted(new()
        {
            Kind = "error",
            Url = "https://shop.example/pay/0123456789abcdef0123456789abcdef?token=1",
            Referrer = "https://other.example/private?q=1",
            Error = new()
            {
                Name = "TypeError",
                Message = "No ada@mail.example",
                Stack = "TypeError: No\n    at pay (https://shop.example/app.js?key=1:3:4)",
                Handled = true,
                Release = " 1.4.0 ",
                Environment = "production",
                Tags = TestEvents.Json("""{"area":"cart","attempt":2,"apiToken":"x","note":"to ada@mail.example","deep":{}}"""),
            },
        });

        Assert.Equal(EventKind.Error, collected.Kind);
        Assert.Equal(("/pay/[token]", null, null, "other.example"), (collected.Page.Path, collected.Page.Query, collected.Page.ReferrerPath, collected.Page.ReferrerDomain));
        var error = collected.Error!;
        Assert.Equal(("TypeError", "No [email]", true, "1.4.0", "production"), (error.Name, error.Message, error.IsHandled, error.Release, error.Environment));
        Assert.Equal([new ErrorFrame("https://shop.example/app.js?key=[hidden]", "pay", 3, 4)], error.Frames);
        Assert.Equal([new ErrorTag("area", "cart"), new("attempt", "2"), new("note", "to [email]")], error.Tags);
    }

    [Fact]
    public void Create_CutsWhatIsTooLong()
    {
        var long_ = string.Concat(Enumerable.Repeat("word ", 10_000));
        var error = Read(new() { Name = long_, Message = long_, Stack = long_, Release = long_, Environment = long_ });

        Assert.InRange(error.Name.Length, 1, ErrorLengths.Name);
        Assert.InRange(error.Message.Length, 1, ErrorLengths.Message);
        Assert.InRange(error.Stack!.Length, 1, ErrorLengths.Stack);
        Assert.InRange(error.Release!.Length, 1, ErrorLengths.Release);
        Assert.InRange(error.Environment!.Length, 1, ErrorLengths.Environment);
    }

    [Fact]
    public void Issues_AreTheSameAcrossReleasesBrowsersAndHashedFiles()
    {
        var chrome = Stack("at Cart.total (https://a.example/assets/app-4f9d2c1ab3.js:10:20)");

        Assert.Equal(chrome, Stack("at Cart.total (https://a.example/assets/app-99aa2c1ab3.js:11:24)"));
        Assert.Equal(chrome, Stack("total@https://a.example/assets/app-4f9d2c1ab3.js:10:20"));
        Assert.NotEqual(chrome, Stack("at Cart.price (https://a.example/assets/app-4f9d2c1ab3.js:10:20)"));
        Assert.NotEqual(Stack("at t (https://a.example/a.js:1:20)"), Stack("at t (https://a.example/a.js:1:900)"));
    }

    [Fact]
    public void Issues_WithoutAStackAreComparedByTheirWords()
    {
        Assert.Equal(Message("Order 17 of 'ada' failed"), Message("Order 99 of 'bob' failed"));
        Assert.NotEqual(Message("Order 17 failed"), Message("Payment 17 failed"));
    }

    [Fact]
    public void Issues_FollowTheFingerprintOfTheCaller()
    {
        var own = TestEvents.Json("""["checkout","card"]""");

        Assert.Equal(Read(new() { Message = "a", Fingerprint = own }).IssueId, Read(new() { Message = "b", Stack = "at x (https://a.example/a.js:1:2)", Fingerprint = own }).IssueId);
        Assert.NotEqual(Read(new() { Message = "a", Fingerprint = own }).IssueId, Read(new() { Message = "a" }).IssueId);
    }

    [Fact]
    public void Create_ReadsVitalsAtTheMomentOfTheirView()
    {
        var collected = TestEvents.Accepted(new()
        {
            Kind = "vitals",
            Url = "/a",
            Host = "shop.example",
            Vitals = new(Lcp: 2500.04, Inp: -1, Cls: 0.12345, Fcp: double.MaxValue, Ttfb: null, Age: 90),
        });

        Assert.Equal(new WebVitals(2500, null, 0.1235, null, null), collected.Vitals);
        Assert.Equal(TestEvents.Now.AddSeconds(-90), collected.OccurredAt);
        Assert.Equal(TestEvents.Now, TestEvents.Accepted(new() { Kind = "vitals", Url = "/", Vitals = new(1, null, null, null, null, Age: 1e9) }).OccurredAt);
    }

    [Fact]
    public void Create_RefusesWhatHoldsNothing()
    {
        Assert.Equal(PayloadProblem.NoVitals, TestEvents.Create(new() { Kind = "vitals", Url = "/" }).Problem);
        Assert.Equal(PayloadProblem.NoVitals, TestEvents.Create(new() { Kind = "vitals", Url = "/", Vitals = new(-1, null, null, null, null, null) }).Problem);
        Assert.Equal(PayloadProblem.ErrorRequired, TestEvents.Create(new() { Kind = "error", Url = "/" }).Problem);
        Assert.Equal(PayloadProblem.ErrorRequired, TestEvents.Create(new() { Kind = "error", Url = "/", Error = new() { Name = " " } }).Problem);
    }

    [Fact]
    public void Spooled_ErrorsComeBackWhole()
    {
        var collected = TestEvents.Accepted(new()
        {
            Kind = "error",
            Url = "/",
            Error = new() { Message = "x", Stack = "at a (https://a.example/a.js:1:2)", Tags = TestEvents.Json("""{"a":"b"}""") },
        });

        var json = JsonSerializer.Serialize(collected, CollectorJsonContext.Default.CollectedEvent);

        Assert.Equivalent(collected, JsonSerializer.Deserialize(json, CollectorJsonContext.Default.CollectedEvent), strict: true);
    }

    private static Guid Stack(string line) => Read(new() { Name = "TypeError", Message = "x", Stack = line }).IssueId;

    private static Guid Message(string message) => Read(new() { Message = message }).IssueId;

    private static ErrorReport Read(ErrorPayload error) => TestEvents.Accepted(new() { Kind = "error", Url = "/", Error = error }).Error!;
}
