# Visibeam.Collector

**Purpose.** The ingestion host: receives events, answers when they are safe, reports its health. Stateless apart from the spool directory.

**Depends on.** `Visibeam.Domain`, `Visibeam.Ingestion`, `Visibeam.Storage`.

| Route | Answer |
|---|---|
| `POST /api/collect` (path configurable) | 200 stored or ignored, 400 invalid, 404 unknown site, 500 not storable, 503 send again with the same id, 429 too many errors of this site in this minute |
| `POST /api/collect/batch` | 200 with a list of problems by index; at most 500 events |
| `GET /beam.js`, `/beam.vitals.js`, `/beam.errors.js` | The tracker and its two parts; the name comes from `Branding` |
| `GET /health/live`, `GET /health/ready` | Ready is unhealthy without a writable spool, degraded while the database is away or events were set aside |

**Invariants.** The workspace of an event comes from the site directory, never from the payload. The host does not run migrations.
