namespace Visibeam.DataSeeder.Demo;

internal sealed record DemoStep(DemoPage Page, string? Action = null, IReadOnlyDictionary<string, object>? Properties = null, string? Identity = null)
{
    public bool IsIdentification => Identity is not null && Action is null;
}
