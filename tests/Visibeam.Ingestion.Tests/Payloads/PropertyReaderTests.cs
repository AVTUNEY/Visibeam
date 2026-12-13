using Visibeam.Domain.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Tests.Payloads;

public sealed class PropertyReaderTests
{
    [Fact]
    public void Read_KeepsTypesAndFlattensObjects()
    {
        var properties = Read("""{"plan":"pro","seats":3.14159,"trial":false,"at":"2026-03-10T10:00:00Z","tags":["a", "b"],"a":{"b":{"c":1}},"none":null}""");

        Assert.Equal(
            [
                new("plan", PropertyKind.Text, "pro"),
                new("seats", PropertyKind.Number, null, 3.1416m),
                new("trial", PropertyKind.Boolean, "false"),
                new("at", PropertyKind.Date, null, Date: new DateTimeOffset(2026, 3, 10, 10, 0, 0, TimeSpan.Zero)),
                new("tags", PropertyKind.List, "[\"a\",\"b\"]"),
                new("a.b.c", PropertyKind.Number, null, 1m),
                new("none", PropertyKind.Text, null),
            ],
            properties);
    }

    [Theory]
    [InlineData("2026-13-01T00:00:00Z")]
    [InlineData("2026-03-10")]
    public void Read_TreatsImpossibleDatesAsText(string value) => Assert.Equal(PropertyKind.Text, Read($$"""{"a":"{{value}}"}""")[0].Kind);

    [Fact]
    public void Read_RefusesWhatCannotBeStored()
    {
        Assert.Equal(PayloadProblem.NumberOutOfRange, Problem("""{"a":1e15}"""));
        Assert.Equal(PayloadProblem.NumberOutOfRange, Problem("""{"a":1e400}"""));
        Assert.Equal(PayloadProblem.PropertiesNotAnObject, Problem("[1]"));
        Assert.Equal(PayloadProblem.PropertiesTooDeep, Problem(string.Concat(Enumerable.Repeat("{\"a\":", 40)) + "1" + new string('}', 40)));
    }

    [Fact]
    public void Read_CountsEmptyObjectsAndDoesNotCopyALongKeyForEachMember()
    {
        var members = string.Join(',', Enumerable.Repeat("\"\":{}", 50_000));
        var before = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(PayloadProblem.TooManyProperties, Problem($"{{\"{new string('k', 250_000)}\":{{{members}}}}}"));

        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 20_000_000);
    }

    [Fact]
    public void Read_CutsALongKeyOnce()
    {
        var key = new string('k', FieldLengths.PropertyKey - 2);

        Assert.Equal($"{key}.a", Read($"{{\"{key}\":{{\"abc\":1}}}}")[0].Key);
    }

    private static PayloadProblem? Problem(string json) => PropertyReader.Read(TestEvents.Json(json), []);

    private static List<EventProperty> Read(string json)
    {
        var properties = new List<EventProperty>();
        Assert.Null(PropertyReader.Read(TestEvents.Json(json), properties));
        return properties;
    }
}
