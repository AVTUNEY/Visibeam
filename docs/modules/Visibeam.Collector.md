# Visibeam.Collector

**Purpose.** The ingestion host: receives events, answers when they are safe, reports its health. Stateless apart from the spool directory.

**Depends on.** `Visibeam.Domain`, `Visibeam.Ingestion`, `Visibeam.Storage`.

| Route | Answer |
|---|---|
| `POST /api/collect` (path configurable) | 200 stored or ignored, 400 invalid, 402 plan used up (ADR-0017), 404 unknown site, 500 not storable, 503 send again with the same id, 429 too many errors of this site in this minute |
| `POST /api/collect/batch` | 200 with a list of problems by index; at most 500 events |
| `POST /api/collect/replay`, `/interactions`, `/page` | A chunk of a replay, clicks and scroll depth, the picture of a page. 200 stored, 400 unreadable, 403 no valid pass or switched off, 404 the view is not stored, 409 the recording is over, 429 the site has recorded enough today, 503 again later (ADR-0014) |
| `GET /beam.js`, `/beam.vitals.js`, `/beam.errors.js`, `/beam.recorder.js` | The tracker and its parts; the name comes from `Branding` |
| `GET /q/{slug}` | 302 to the destination of a tracked link, 404 unknown, 503 while the list of links was never read (ADR-0009) |
| `GET /p/{slug}` | A transparent GIF of one pixel that is never kept, 404 and 503 as above |
| `GET /health/live`, `GET /health/ready` | Ready is unhealthy without a writable spool, degraded while the database is away or events were set aside |

**Links and pixels.** `Opening` finds the slug in memory, records a view through `EventCollector` and waits at most 250 milliseconds for it.
Nothing from the request reaches the redirect. `HEAD` gets the same answer and is not counted.

**Recording.** `RecorderInvitations` decides whether the answer to a view invites the recorder. Limits are in the configuration section `Recording`. At most two bodies
per processor are unpacked at once; the rest get 503.

**Invariants.** The workspace of an event comes from the site directory, never from the payload. The host does not run migrations.
