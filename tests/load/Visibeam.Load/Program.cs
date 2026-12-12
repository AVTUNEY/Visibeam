using Visibeam.Load;
using Visibeam.Load.Collecting;
using Visibeam.Load.Reports;

const string Usage = "Usage: collect --sites <id>,<id> [--rates 2000,4000] [--seconds 120] | reports [--days 30] [--runs 30]. See tests/load/README.md.";

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, pressed) =>
{
    pressed.Cancel = true;
    cancellation.Cancel();
};

switch (args.FirstOrDefault())
{
    case "collect":
        return await CollectorLoad.RunAsync(LoadSettings.Read(args[1..]), cancellation.Token);
    case "reports":
        return await OverviewLoad.RunAsync(LoadSettings.Read(args[1..]), cancellation.Token);
    default:
        await Console.Error.WriteLineAsync(Usage);
        return 2;
}
