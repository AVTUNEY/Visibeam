# ADR-0002: An acknowledged event is a stored event

Status: accepted (M0).

## Guarantee

The collector answers 200 only after the event is committed in PostgreSQL or flushed to the spool on disk, where it stays until it is
committed or an operator decides. A repeated event with the same id is stored once. Anything else gets a status that tells the client to retry or to stop.

## Path of an event

1. **Validate and enrich** in the request. No database access. Invalid: 400, never retried.
2. **Enqueue** on a bounded channel and wait for the result. The request holds its place in the queue.
3. **Write in batches.** A writer takes what is waiting, up to 1,000 events, and commits one transaction. `COPY` fills a
   temporary staging table and `insert … select` moves the rows on, because PostgreSQL refuses `COPY` into tables with row-level security.
   There is no artificial delay: while one batch commits, the next one fills. Every request in the batch is then answered.

This is group commit. Latency is about two batch commits, and there is nothing in memory that has been acknowledged.

## When something fails

| Situation | Behaviour |
|---|---|
| Queue full | 503 with `Retry-After`. Not acknowledged, so nothing is lost silently. Counted in `collector.rejected` |
| Database down or commit fails | The batch is appended to the spool and flushed to disk, then acknowledged. The writer keeps spooling until a probe succeeds |
| Commit outcome unknown (connection lost during commit) | Same as above. Event ids make the replay safe |
| One bad event in a batch | The batch is split in halves until the bad event is alone. It goes to `spool/rejected` and the request gets 500 |
| A spooled event is refused on replay, or a file is too old | It was acknowledged, so it is never deleted: it moves to `spool/rejected` or `spool/expired`, is logged as critical, counted, and makes the health check report a warning until an operator replays or removes it |
| Spool full or disk error | 503. Not acknowledged |
| Graceful stop | Stop accepting, drain the queue, then exit. Waiting requests are answered |
| Crash | Nothing acknowledged was only in memory. Spool files are replayed on the next start |

## No duplicates

- The tracker creates the event id and reuses it when it retries. Server-side callers may send one. Otherwise the collector creates it
  before enqueueing, so a spooled batch can be replayed safely. A server-side caller that retries without an id can create a duplicate;
  the documentation says so.
- Within a batch the first event with an id wins; the rest are dropped before anything is written.
- The writer inserts ids into `event_receipts` with `on conflict do nothing returning` in the same transaction as the events, and
  copies only the events whose id was new. The key is `(site_id, event_id)`, so one customer cannot block another's ids.
- Receipts are kept for 14 days. The spool refuses to replay files older than 13 days; they move to `spool/expired` and raise an alert.

## Consequences

- The collector needs a persistent, writable directory, in a container a volume. The readiness check fails if it cannot write there.
  Whether it is persistent cannot be detected, so the compose file declares the volume and the documentation insists on it.
- Browsers do not wait for the answer, so latency is invisible to visitors. The tracker retries network errors and 503 with the same id.
- Rejected: answering 202 from memory, which loses acknowledged events in a crash, and flushing every event to disk first, which costs
  a disk flush on the normal path and gains nothing over the database's own log.
