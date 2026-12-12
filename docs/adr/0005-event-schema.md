# ADR-0005: Event schema

Status: accepted (M0). Revisited with measurements in M1 and M8.

| Table | Purpose | Key |
|---|---|---|
| `events` | One row per page view, custom event, link click, pixel view. Partitioned by month | `(occurred_at, id)` |
| `sessions` | Session attributes and identity | `id` |
| `visits` | Boundaries of each visit, and counts for fast totals | `id` |
| `event_properties` | One row per property, typed columns. Partitioned by month | `(occurred_at, event_id, key)` |
| `session_properties` | Last value per property | `(session_id, key)` |
| `revenue` | Amounts with currency. Partitioned by month | `(occurred_at, event_id)` |
| `event_receipts` | Ids seen in the last 14 days | `(site_id, event_id)` |

## Decisions

1. **Session attributes are copied onto each event.** Most reports group or filter by them, and a join of millions of events with
   sessions costs more than the space. They never change after the first event, so the copies cannot drift. Identity can change, so it
   stays in `sessions`.
2. **The channel is computed at ingestion** from referrer, parameters and medium, and stored per event. A visit's channel is the first
   one that is known, otherwise direct. Changing the rules needs a backfill; the rule version is in `docs/metrics.md`.
3. **Web vitals and errors are not events.** They get their own tables in M5, so page-view queries never have to exclude them.
4. **`visits` holds exact counts per visit.** A visit that lies completely inside a range can be read from there; only visits that cross
   an edge need their events. Totals stay exact without scanning every event.
5. **Partitions are created ahead** by the migration step and a daily job, with a default partition for dates outside the range.
   Historical events create their month on demand.
6. **Text lengths are limited** at ingestion to the same sizes as the reference, so grouped values agree.
