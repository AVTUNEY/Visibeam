# ADR-0008: Removing the data of a site

Status: proposed (M2).

Resetting a site removes what was collected, deleting a site removes the site as well. Both can mean millions of rows, while visitors keep sending.

## What happens

1. The service checks the role and the typed name and writes one mark on the site: `reset_requested_at` or `deleted_at`. The request ends there,
   so a closed browser or a restart changes nothing.
2. `SiteErasureService` in the web host finds marked sites through `sites_to_erase()`, a `security definer` function that returns ids only, and
   opens one `TenantSession` per piece.
3. A piece is one short transaction: up to 5,000 rows by time, or 500 sessions with everything that hangs on them. After each piece it rests as
   long as the piece took. Every piece first locks the row of the site, so two hosts take turns and a changed mark ends the run.
4. Order: properties, revenue, events, web vitals and errors by time, then sessions with visits and traits, then issues without
   errors, then receipts, then the mark itself.

Sessions are locked in id order, like the event writer does. An event is therefore stored either before its session is removed, and goes with it,
or afterwards, and starts a new session. There is never an event without its session or visit.

## Events that arrive meanwhile

| Event | Reset | Delete |
|---|---|---|
| Happened before the mark, already stored | Removed | Removed |
| Happened after the mark, while data is being removed | Kept. A visit that was open is counted again from what is left | Not stored |
| Happened before the mark, arrives afterwards from a spool or with an explicit time | Stored, if it arrives after its turn. A reset is often followed by importing history, so old times are not refused | Not stored |
| Arrives after the site is gone | – | 404, the site is unknown |

A collector learns about a deletion within 15 seconds. Until then it answers 200, and the writer leaves the event out, because it stores receipts
only for sites that are not deleted. The same holds for a spooled event of a deleted site, so this is the one exception to ADR-0002. The row of the
site goes last, at least one minute after the deletion, when every batch that began earlier has ended.

A visitor whose visit spans the reset keeps the session with its device, place and identity, because events after the reset need it. Traits from
before are removed. Receipts are removed too, so a client that repeats an event from before the reset after it is done stores it again.

## Consequences

- Numbers fall while a reset runs; the settings page says so and shows when it is done.
- Segments, cohorts and notes survive a reset and go with a deletion.
- There is no undo. Backups of the database are the operator's.
- The writer reads the sites of a batch once more, by primary key, in the statement that stores the receipts.

## Rejected

- One transaction: it holds locks and dead rows for minutes, and the 30 second limit of the web role ends it.
- Hiding events older than the reset instead of removing them: the customer asked for the data to be gone, and imports of history would vanish.
- Stopping collection during the reset: collectors learn of it at different times, and events would be lost.
