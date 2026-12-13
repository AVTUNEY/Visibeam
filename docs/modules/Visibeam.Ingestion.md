# Visibeam.Ingestion

**Purpose.** Turns a request into a `CollectedEvent` and sees it safely into storage. Hot path.

**Depends on.** `Visibeam.Domain`.

| Folder | Holds |
|---|---|
| `Payloads` | The collection payload, its validation, typed properties, revenue |
| `Enrichment` | Addresses, campaigns, channels, browser and device, bots, client address, place |
| `Identity` | Salt period and session key (ADR-0003) |
| `Queueing` | Bounded intake, batch writer, health and metrics (ADR-0002) |
| `Spooling` | Events on disk while the database is away, and their replay |
| `Monitoring` | Web vitals, errors, scrubbing of secrets, stack frames, identity of issues, limit per site (ADR-0010). `Collection:ErrorsPerMinute`, 120 by default, counts per collector |
| `Recording` | The sealed pass of the recorder, the sample, and reading what it sends: unpacking with a limit, checking the moments, times by our clock (ADR-0014) |
| `Sites` | In-memory list of sites by id, and of links and pixels by slug, refreshed every 15 seconds |
| `Reporting` | Totals since the start and the report of the collector, written to the database every ten seconds (ADR-0017) |

**Invariants.** `EventIntake.EnqueueAsync` completes only when the event is stored, spooled or refused. The client address lives in
`RequestOrigin` and never reaches `CollectedEvent`, a log or the spool.

**Log events.** 1001 to 1099 writing, 1101 to 1199 spool, 1201 to 1299 replay, 1301 to 1399 sites, 1401 to 1499 reports.
