# Visibeam.Client

Reads and changes what the dashboard shows, and sends events from a server. Needs .NET 10 and nothing else, and can be trimmed.

```csharp
var client = new VisibeamClient(http, new() { Address = new("https://analytics.example"), Key = key });
var overview = await client.Reports.GetOverviewAsync(site, new() { Range = "7d" });

await foreach (var row in Pages.ReadAllAsync<ValueRow>(
    async (page, token) => await client.Reports.GetListAsync(site, "pages", new() { Page = page }, token)))
{
    Console.WriteLine($"{row.Values[0].Value}: {row.Numbers.Visitors}");
}

var collector = new VisibeamCollector(http, new() { Address = new("https://collect.example"), Site = site });
await collector.SendAsync(new ServerEvent { Name = "signup", Url = url, UserAgent = userAgent, Ip = ip });
```

A refused request throws `VisibeamException` with the status and a code. After 429 a request is repeated; a GET or an event also after 502, 503, 504 or a
broken connection. The folder `Generated` is written by `scripts/build-api.sh`.
