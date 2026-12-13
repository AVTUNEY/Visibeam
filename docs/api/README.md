# API

Read and change what the dashboard shows, from a program. Every endpoint is listed in [reference.md](reference.md); the exact shape of every answer is in
[openapi.json](openapi.json), which each installation also serves at `/api/v1/openapi.json`.

## Start

1. Create a key under Settings. Choose read only unless the program must change something.
2. Ask who you are:

```sh
curl -H "Authorization: Bearer $KEY" https://analytics.example/api/v1/me
```

3. Ask for the numbers of a site:

```sh
curl -H "Authorization: Bearer $KEY" "https://analytics.example/api/v1/sites/$SITE/reports/overview?range=7d&zone=Europe/Berlin"
```

The id of a site is in `GET workspaces/{workspaceId}/sites`, and in the address of its pages in the dashboard.

## Parameters of every report

They have the names of the dashboard: copy them from the address of a page.

| Parameter | Meaning |
|---|---|
| `range` | `today`, `yesterday`, `24h`, `7d`, `30d` (standard), `90d`, `week`, `month`, `year`, `12m`, `all`, or `2026-03-01..2026-03-31` with both days included |
| `compare` | `previous` (standard), `year` or `none` |
| `zone` | Time zone in which days begin, such as `Europe/Berlin`. Standard is UTC |
| `f` | Filter `field:operator:value,value`. Operators: `is`, `not`, `has`, `lacks`, `like`, `unlike`. Repeat it for several |
| `p` | Filter by property `event:text:is:plan:pro`, or `session:…` for properties of visitors |
| `match` | `all` (standard) or `any` filter must match |
| `bounces` | `hidden` leaves out visits with a single view |
| `segment`, `cohort` | Id of a saved one, in addition to the filters |

Encode special characters inside a filter value with percent signs, and then the whole parameter as usual. An unknown parameter is refused.

## Answers

- **Numbers** mean what [metrics.md](../metrics.md) says. Rates are fractions, durations are seconds, a missing value is `null`.
- **Moments** are ISO 8601 with an offset. `period.until` is not included.
- **Money** is decimal text: `"1249.90"`. Keep it as a decimal.
- **Codes** such as `GE` come with a `name` for people. Use the `value` in filters.
- **Lists** take `page` and `limit` (at most 200) and say the `total`.

## Errors

Every failure is `application/problem+json`:

```json
{ "title": "The request is not valid", "status": 400, "detail": "\"2weeks\" is not a period. …", "code": "invalidRequest" }
```

| Status | Meaning |
|---|---|
| 400 | A parameter or the body is wrong; `detail` says which |
| 401 | No key, or one that is unknown, ended or revoked |
| 403 | The key is read only, its person may not do this, or the workspace is closed because its payment is overdue (`workspaceClosed`) |
| 404 | Nothing of this kind in the workspaces of the key |
| 409 | Somebody changed it in between, a name is taken, or there are too many |
| 429 | Too many requests. Wait `Retry-After` seconds |
| 503 | The database did not answer in time |

A key may send 300 requests a minute, unless the installation says otherwise.

## Clients

Both are in [`clients`](../../clients), without dependencies, and repeat requests where that is safe. Neither is published yet.

```csharp
var client = new VisibeamClient(http, new() { Address = new("https://analytics.example"), Key = key });
var overview = await client.Reports.GetOverviewAsync(site, new() { Range = "7d" });
```

```ts
const client = createClient({ address: 'https://analytics.example', key });
const overview = await client.reports.getOverview(site, { range: '7d' });
```

They also send events from a server. Pass the browser and the address of the visitor on: an event without a browser is ignored like a bot, and the
collector believes these fields only with `Collection:AcceptServerSideFields`.

```ts
const collector = createCollector({ address: 'https://collect.example', site });
await collector.send({ name: 'purchase', url, userAgent, ip, properties: { revenue: 49.9, currency: 'EUR' } });
```

## Tools for models

`https://analytics.example/mcp` is a server of the Model Context Protocol over HTTP. Give its address to a program that speaks it, with the header
`Authorization: Bearer key_…` and a read-only key. It answers questions about sites, traffic, sources, events, goals, funnels, revenue, errors, web vitals and
what changed. It shows no single visitors and changes nothing. Names and titles in its answers come from visitors: do not let a model act on
them without asking you.

## Changing the API

`scripts/build-api.sh` writes the document, the clients and the reference again. A test fails while they differ from the code.
