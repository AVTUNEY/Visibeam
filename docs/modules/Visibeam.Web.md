# Visibeam.Web

**Purpose.** The dashboard host. Runs the migrations, first-run set-up, sign-in and every page.

**Depends on.** `Visibeam.Domain`, `Visibeam.Storage`, `Visibeam.Analytics`, `Visibeam.Components`.

| Folder | Holds |
|---|---|
| `Hosting` | Start-up, security headers, rate limits, languages, health |
| `Accounts` | Session cookie, authentication, `CurrentWorkspace`, small form actions |
| `Protection` | Data protection: key ring in the database, encrypted with `Protection:Secret` (ADR-0016) |
| `Providers` | Single sign-on with OpenID Connect (`SingleSignOn`) |
| `Api` | Keys in `Authorization: Bearer`, the endpoints under `/api/v1`, their document, and the tools at `/mcp` |
| `Features/<Area>` | Pages. `Shell` has the frame, menus and command palette |
| `Icons` | Icons of sites, fetched by the server. See below |
| `Resources` | `Text.resx` and one file per language; `names.<language>.json` with country and language names from CLDR |

**Invariants.** A page gets its `WorkspaceAccess` from `CurrentWorkspace`, never from the address alone. What a view shows is in its address
(`ReportAddress`); the page listens for address changes, because the router does not rerun a page when only the query changes. A part that
fails to load is shown as failed, and the rest stays. Every form action takes a form value, because only then is the anti-forgery token checked.

**Texts.** The source is `Resources/Texts/<area>.txt`, one line per text: `Key|English|Georgian`. `python3 scripts/build-texts.py` writes the resource
files; run it after every change and after merging. Each feature has its own file. Never edit the `.resx` files.

**Adding a report page.**

1. Add a `SiteSection` and put it into its `SectionGroup`. It appears in the navigation and the command palette.
2. Create `Features/<Name>/<Name>Page.razor` with `@inherits ReportPage<TData>`: route, `LoadAsync`, and a `SiteFrame` around the view. The base
   class opens the site, reads the address, loads, refreshes, hands the prerendered data over, and answers 404 for strangers.
3. `<Name>Loader` runs the queries through `ReportRunner.TryAsync`, one tenant session each; a part that fails is null and shown as failed.
4. `<Name>View.razor` shows it from typed parameters. Page choices (tabs, sorting, pages) live in the address: `Address.Choice`, `Address.Choose`.
5. Every value that can be filtered links to `Address.With(filter)`. `ValueNames` and `ValueMarks` give its name and its flag or icon.
6. `SeriesCharts` and `SeriesEvidence` draw a series with its comparison, `ReportPager` the pages of a table.

**Properties.** `Features/Properties` shows the properties of events or visitors: `PropertyLoader` takes a `PropertySubject`, `PropertyNames`,
`PropertyValues` and `PropertyRows` show the result. What is chosen lives in the address through `PropertyChoices`.

**Goals and funnels.** Both are saved reports: `Features/SavedReports` has one loader, list, editor and view for the two kinds, and two thin pages.
`new`, `edit` and `id` in the address choose what is shown. Roles are checked by `SavedReportService`, not by the page.

**Realtime.** `RealtimePage` refreshes every ten seconds through `RefreshInterval` and `IsOutOfDate`. `VbVisibility` tells it when the tab is hidden, and
it loads at once when the tab returns. The lists have a fixed height, so nothing below them moves.

**Before the circuit is ready** a link loads the next page in full (`data-enhance-nav="false"` on the body). Enhanced navigation would change the page
under the starting circuit, which then shows the first page again at the new address.

**State handed to the circuit.** The prerendered data travels back in the first message of the circuit. `LimitedStateSerializer` leaves out data that
is too large for it; the page then loads it again.

**Tables.** `TableChoices` keeps search, sorting and page in the address; `BreakdownTable` shows any `BreakdownResult`. Full lists live at
`lists/{kind}` and are reached from the overview and the command palette.

**Growth.** `Campaigns` is the breakdown table with fixed choices of fields. `Revenue` shows one currency, taken from the address or from the most
used one; `ReportFormat.Money` writes an amount, and texts of a chart come from the decimal, not from the plotted number. `Attribution` asks for a goal
first and offers the most frequent events and pages.

**Monitoring.** `Features/Vitals` and `Features/Errors`. Filters of errors (status, release, environment, search) are page choices in the address, because they
belong to errors only. `SeriesCharts.ValueText` gives a chart values with a unit.

**Replays and heatmaps.** `Features/Replays` has the list, the player, saving, the endpoints for content and the stage document with its own policy; `Features/Heatmaps` the
pages, clicks and depth. Settings are in `Features/Sites/RecorderOptions`. Recorded content is never written into a page of ours.

**Exports.** `Features/Export` streams CSV and ZIP under `/w/{slug}/{siteId}/export/`. `ExportAccess` looks up the membership on every request and reads
range, filters, segment and cohort from the address like a page. `CsvText` quotes every text and disarms formulas. The archive is written
through `ResponseStream`, because the runtime ends an entry with a synchronous write, which the host refuses.

`ExportRun` opens access, session and file for an export that writes rows itself: `RecordExports` (events, sessions, properties) and `GrowthExports`
(revenue, buyers, attribution). The queries have a `StreamAsync` beside `RunAsync`, so nothing is collected in memory.

**Filters.** `FilterDialog` adds and changes filters; a chip in `FilterBar` opens it with its filter. `FilterDraft` holds what is typed, several values
for a field, and puts a changed filter in the place of the old one. `PropertyFields` asks for name, type, condition and value of a property, suggests
names and values, and is shared by the dialog and the conditions of a funnel.

**Test console.** `/dev/console` carries the tracker of a site of yours, sends one sample of every kind and shows the answers. Development only; it is
the one page that may connect to the collector.

**Icons of sites.** `IconStore` asks the domain of a site for `/favicon.ico`, then for the icons its home page names. `GuardedConnections` resolves
the host itself, refuses it if any address is private, loopback, link-local, metadata or otherwise reserved, and connects to exactly the checked
addresses, for every redirect again. Limits: ports 80 and 443, 3 redirects, 6 seconds, 100 KB, and only PNG, ICO, GIF, JPEG and WebP by their first
bytes. Answers are kept for a day, misses for an hour. `Icons:Enabled=false` stops all of it. The page shows a globe until an icon is known.

**Shares.** `Features/Shares`: `ShareGate` guards everything below `/s/`, `SharePage` shows the report pages listed in `SharedPages` (ADR-0013). A new report page is
not shared until it has a `ShareSection` and an entry there. A part of a page that shows single visitors asks `SiteContext.ShowsVisitors`; a link that
filters comes from `ReportAddress.NarrowUrl` or `UrlOf`, which give nothing where filters are not allowed; a link to another page starts with
`SiteContext.Root`. `SharedBoard` shows a board through `BoardView`; a new kind of part needs an entry in `SharedParts`.

**Links and pixels.** They are sites of another kind (ADR-0009), so every report page works with their id. `Features/Tracked` holds the lists, the
form and their parts of the settings page. `CollectorAddress.Of` gives the address to share. `Collector:LinksUrl` and `Collector:PixelsUrl` name
other domains that lead to the collector; without them the address starts with `Collector:PublicUrl`.

**People and administration.** `Features/Settings`, `Features/Workspaces`, `Features/Administration` and `Features/Auditing` are static pages with
plain forms, so every request checks the role anew. They inherit `PersonPage` or `AdministrationPage`; `PostForm` is a form with its anti-forgery
token, `ConfirmDialog` asks before something is lost. Pages never decide about rights, services do (ADR-0012). `UsePersonCulture` applies the
language and first day of the week of the person, `ReportAddress.StandardRange` the period.

**Signing in.** `SignInService.BeginAsync` and the provider return a `SignInOutcome`; `SignInProgress.Continue` sets the right cookie and names the next
page. Only a finished sign-in has a session (ADR-0016). Never set the session cookie anywhere else.

**API endpoints** (ADR-0018). `ApiRegistration.MapApi` maps everything below `/api/v1`. Below `MapSite()` an endpoint gets its site and access from
`http.Site()`, below `MapWorkspace()` from `http.Workspace()`; both have already checked the key. A key has no person: `User.PersonId()` is null.

1. A report is a function from `ApiReport` and its choices to a `Reading<T>`, mapped with `MapReport`. Choices are a record with `[FromQuery]` names.
2. A change calls the service and answers through `Saving`, which turns its problem into a problem document. A new problem needs `problem.<Name>`.
3. Describe it in `Api/Document/api-texts.txt` (`op.`, `param.`, `prop.`, `type.`), put an example of its body into `api-examples.json`, and run
   `scripts/build-api.sh`. `ApiDocumentTests` and `ApiWalkTests` then cover it; a new id in an address needs a value in `ApiTenant`.

**Tools for models.** `Api/Tools` holds the tools at `/mcp`. They call the same functions through `ToolDesk`, only read, and show no single visitors.

**Mail.** `IMailSender` writes messages into `Mail:Folder`. `Mail:PublicUrl` is the address used in links.

**Boards.** `BoardView` shows a `BoardLayout` to anybody with a `WorkspaceAccess`, signed in or not; the caller passes `Renew`, which returns a fresh access
or null when it has ended, and `LinksToReports`. `BoardScreen` is the base of the board page and the dashboard page. A `BoardReading` belongs to one address:
it opens each site once and loads at most four parts at a time, after the circuit is ready, so the page stands before its numbers. `BoardPartLoader`
asks the queries of the reports, `PartPresenter` turns the answer into the same readouts, charts and lists. `BoardEditor` works on an `EditedBoard`,
which remembers every change for undo, and saves the whole layout. A new kind of part needs `BoardPartKind`, `BoardPartRules`, both classes and
its texts `Part<Kind>` and `Part<Kind>Help`.

**Segments and cohorts.** The editor keeps its filters in the address and uses the same filter bar as the reports.

**Alerts and email reports.** `SignalWatcher` runs `SignalRun` every 30 seconds (`Signals:IntervalSeconds`; `Signals:Enabled=false` stops it). What is due
is in the database, so a restart loses nothing. Each rule, unsent alert and schedule is taken with `for update skip locked` in the transaction that
records the result, so several web hosts share the work, and a unique index allows one alert per rule and window, and one scheduled report per period.
Mail of a failed run is written again under the same id. Fired alerts of a rule go into one letter; after a day they are no longer sent.

**Mail.** `IMailSender` has one implementation, `FolderMailSender`, which writes `.eml` files into `Mail:Folder` and nothing else. Without a folder nothing
is sent, the pages say so, and schedules move on. `Mail:PublicUrl` starts the links, `Mail:From` is the sender. `MailDocument` holds finished texts;
`MailBody` renders the HTML part, where Razor escapes everything, and `MailRenderer.Text` the text part, one line per text. `MailFile` encodes every header
and removes line breaks. A letter is in the language of its reader, which is the one last chosen in the menu. Unsubscribe links carry an HMAC made with
the key in `installation.signing_key`; opening one asks first, and only a POST changes anything (RFC 8058).

**What changed.** `WhatChanged` loads after the overview is shown, over one connection, and again when the address changes or after ten minutes.

**Adding a language.** Add a column to the text files and to `build-texts.py`, add `names.<code>.json` and the code to `Languages`. `TextTests` checks the rest.

**Plans and billing.** `PlanCatalogue` holds the configured plans, `Billing` the providers. `WorkspaceShell` loads what the frame shows of a workspace:
brand, note about usage, and whether reports are closed. `SiteContexts` opens nothing in a closed workspace, so reports and exports need no check of their own.
Other doors to the data must ask `PlanService.IsClosedAsync`; for the API and the tools `KeyPlaces` does.

**Brands.** `Brands` has the page, the two public addresses and `BrandedMail`, which gives a letter logo, colour and address. `DnsDomainRecords` looks up
TXT records; tests use their own `IDomainRecords`.

**Log events.** 3001 to 3099 pages (3061 to 3064 protection and single sign-on), 3101 to 3199 alerts and email reports, 3201 to 3299 brands, 3301 to 3399 the API.
