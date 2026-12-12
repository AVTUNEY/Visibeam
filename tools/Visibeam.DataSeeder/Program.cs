using Visibeam.DataSeeder;

const string Usage =
    """
    demo --workspace <name> [--create true] [--share true]
    demo --sites shop=<id>,product=<id>,magazine=<id>
    bulk [--events 50000000] [--workers 4]

    Both accept --seed, --months and --until. Details: docs/modules/Visibeam.DataSeeder.md
    """;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, pressed) =>
{
    pressed.Cancel = true;
    cancellation.Cancel();
};

try
{
    var commands = new SeederCommands(SeederSettings.Read([.. args.Skip(1)]), TimeProvider.System, Console.Out);
    switch (args.FirstOrDefault())
    {
        case "demo":
            return await commands.DemoAsync(cancellation.Token) ? 0 : 1;
        case "bulk":
            return await commands.BulkAsync(cancellation.Token) ? 0 : 1;
        default:
            await Console.Error.WriteLineAsync(Usage);
            return 2;
    }
}
catch (SeederException exception)
{
    await Console.Error.WriteLineAsync(exception.Message);
    return 2;
}
