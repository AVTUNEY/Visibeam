# ADR-0018: API, clients and tools for models

Status: proposed (M7).

## One way in

Everything lies under `/api/v1`, on the group of `MapKeyApi()` (ADR-0016). Four filters and one limit stand before every endpoint, so an endpoint
cannot forget them:

1. `MapSite` and `MapWorkspace` look the id of the address up among the workspaces of the key and answer 404 otherwise. An endpoint gets its
   `WorkspaceAccess` from them and has no other way to one. The lookup opens each workspace of the key until the site is found, so row-level
   security decides, not a comparison in code. Both then ask `PlanService.IsClosedAsync` and answer 403 `workspaceClosed` for a workspace whose
   reports are closed (ADR-0017). `KeyPlaces` does this for the tools too. The lists of workspaces still name it and say that it is closed.
2. `ChangeRight` refuses every method but GET to a read-only key. The services check the role again.
3. `CallRules` refuses unknown parameters and numbers out of range. A misspelt `range` would otherwise give 30 days without a word.
4. `ReportOpener` reads period, filters, segment and cohort with `ReportAddress`, as the pages do, and refuses what the pages would ignore.

The endpoints call the queries and services of the pages. A report opens one connection and runs its queries one after another.

## Style

- Parameters have the names they have in the addresses of the dashboard. Codes are lower case: `entrypage`, `previous`.
- A failure is a problem document (RFC 9457) with a `code` that does not change. A missing value is null and stays in the answer.
- Moments carry an offset: that of the requested time zone for periods and series, UTC elsewhere. Weeks begin on Monday, names are English, and
  neither depends on the headers of the request. Amounts are decimal text, because a JSON number loses digits in most languages.
- Paging is by `page` and `limit` (at most 200) with `total`. A page behind the end is empty.
- `/v1` gets new endpoints, properties and choices. Anything that takes something away is a new version.

## Limits

Each key may send `Api:RequestsPerMinute` requests and have `Api:RequestsAtOnce` answered at the same time, so one script cannot take the connections
of the dashboard. Beyond that the answer is 429 with `Retry-After`. The count is kept by each host: several hosts allow more together. A shared
counter would cost a write per request.

## Not in the API

Passwords, keys, second factor, sign-in, people, members, the log, administration, and moving a site, because a key is never more than a member.
Passwords of shares are set in the dashboard only; the API says whether there is one, and a change leaves it as it is. Recordings and pictures of pages
stay in the dashboard, which plays them in a closed frame (ADR-0014); the API lists recordings and gives the numbers of heatmaps. The settings of the
recorder are left out until the owner decides whether a key may switch recording on.

## Document

`/api/v1/openapi.json` is OpenAPI 3.1, made from the endpoints, and needs no key because it holds nothing private. Descriptions and examples live in
`Api/Document`. `ApiDocumentTests` fails if the file in `docs/api` differs or anything lacks a description. The examples of bodies are the requests
that `ApiWalkTests` sends, so they work.

## Clients

`scripts/build-clients.py` writes both clients and `docs/api/reference.md` from the document. A generator of our own, because the known ones bring
a runtime or code that does not pass our rules. Codes are plain strings in .NET, so that a new one does not break an old client.

Both repeat a request after 429, and a GET also after 502, 503, 504 or a broken connection: at most four attempts, after `Retry-After` or a
growing wait with some chance in it. Other changes are not repeated, since they may have happened. Events are repeated, because their id counts once.

## Tools for models

`/mcp` speaks the Model Context Protocol over HTTP, without state, with the same keys, limits and filters of access. Its tools

- only read, and give summaries: no sessions, single events, buyers or recordings. A conversation is copied to third parties;
- say in their descriptions what a number means and how it is misread;
- return at most 50 rows and 60,000 characters, and cut texts at 200;
- put a warning beside every answer that names, titles and paths were written by strangers and are data. This lowers the risk of instructions hidden
  in a page title, and does not remove it. That is why no tool can change anything.

## Proof

`ApiWalkTests` takes the list of operations from the document, checks that it holds every mapped endpoint, and calls each with its own key, the key of
another workspace, ids of another workspace below an own site, a read-only key, the key of a removed member, of a disabled person, a revoked one, and in a closed workspace.
Nothing but the first may succeed, and the stored configuration must stay the same. `ToolTests` does this for the tools with the client of the SDK.

## Rejected

- The workspace in the address of every site: longer addresses for a rule that the lookup enforces anyway.
- Sharing records with the queries for everything: rates and money need another form. Plain rows are shared, and the kept document shows any change.
- Tools that call the API over HTTP: a second request and a second place for errors.
