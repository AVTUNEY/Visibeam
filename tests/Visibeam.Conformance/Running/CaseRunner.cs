using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Products;
using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance.Running;

internal static class CaseRunner
{
    public static async Task<FactSet> RunAsync(IProduct product, string caseName, Scenario scenario, CancellationToken cancellationToken)
    {
        var facts = new FactSet();
        var site = await product.CreateSiteAsync(caseName, scenario.Kind, scenario.CarriesToken, cancellationToken);
        foreach (var item in scenario.Events)
        {
            facts.Add(item.Position, await SendAsync(site, item, cancellationToken));
        }

        foreach (var request in scenario.Reports)
        {
            facts.Add(request.Name, await site.ReadAsync(request, cancellationToken));
        }

        FactDump.Write(caseName, product.Name, facts);
        return facts;
    }

    private static async Task<Delivery> SendAsync(ISite site, TrafficEvent item, CancellationToken cancellationToken)
    {
        var delivery = await site.SendAsync(item, cancellationToken);
        for (var repeat = 1; repeat < item.Sends; repeat++)
        {
            await site.SendAsync(item, cancellationToken);
        }

        return delivery;
    }
}
