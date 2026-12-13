# ADR-0017: Plans, keeping data, brands, visitor data and operations

Status: proposed (M6).

## Plans

Plans are configuration of the web host (`Plans`). Without any there is one plan, `unlimited`. At the start `PlanRegistry` writes them to the table
`plans`, because the collector and the functions of the database need the limits. A plan that is no longer offered stays in the table, so workspaces
that have it keep its limits. A workspace without a row in `workspace_billing` has the plan named by `Plans:Standard`.

```json
"Plans": {
  "Standard": "free",
  "Offered": {
    "free": { "Names": { "en": "Free" }, "MonthlyEvents": 100000, "GraceEvents": 10000, "Sites": 3, "Members": 3, "KeptDays": 365 },
    "team": { "Names": { "en": "Team" }, "Price": "20 EUR a month", "Features": ["WhiteLabel"], "WhenPastDue": "NoAccess", "PastDueDays": 14 }
  }
},
"Billing": { "Provider": "local" }
```

A missing limit means no limit. Nonsense stops the host at the start. Every web host of an installation must have the same plans.

## Counting events

- The writer adds the number of events it stored to `event_usage` in the transaction that stores them, after the receipts removed duplicates. A
  replay or a repeated id therefore counts nothing, and a batch that fails counts nothing.
- One statement per batch, not per event. The row is per workspace, day and one of eight slots chosen by the connection, so parallel writers rarely
  wait for each other. It is the last statement of the transaction, in the order of the workspaces, so nobody waits long or in a circle.
- A month is a calendar month in UTC, and an event belongs to the moment it was stored. Its own time comes from the sender and could be used to avoid a limit.
- Erasing data or moving a site does not change what was counted.

## Above the limit

The limit plus `GraceEvents` is still stored. Then the collector answers 402 with the code `quota_reached` until the next month or a larger plan. 402 rather
than 429, because clients repeat a 429. Links still redirect and pixels still show, only the record is missing. Collectors learn it with the list of
sites, every 15 seconds, so some events more are stored. The decision falls before an event is accepted; what was acknowledged, also on disk, is always stored.
People who manage the workspace see a note from 80% on, and its owners get one email at 80% and one at 100%, if mail is configured.

Sites and members are counted under the lock of the workspace row, in the services. Only websites count as sites: links and pixels cost nothing but events.

## Billing

`IBilling` starts a payment and says where the person goes on. There are `NoBilling`, with which administrators assign plans, and `LocalBilling`
(`Billing:Provider=local`), a practice page that moves no money. A real provider would confirm through `PlanService`, as the practice page does.
After `PastDueDays` an unpaid plan does what `WhenPastDue` says: `KeepWorking`, `NothingNew` (no new sites, links, members) or `NoAccess` (reports,
exports, boards and shared pages closed; plan and settings stay open). Collection continues in every case.

## Keeping data

The shorter of the plan's `KeptDays` and the site's own setting counts, at least 30 days. Days are whole days in UTC. `DataTrim` runs every hour and handles each
site once a day. `sites.data_from` says where data begins, and reports say so when a period starts earlier.

1. A monthly partition is dropped if every site with rows in it has passed its end. The function checks this itself, again under the lock, for a row
   whose site it does not know it says no, and it waits at most 300 milliseconds for the lock, so collection never stands still. One partition per transaction.
2. Everything else goes in small pieces like a reset (ADR-0008), without the receipts.

Because days are exact, most months are nearly empty when they end. Waiting for the whole month would be cheaper and break the promise by up to 31 days.
A plan that keeps less removes nothing in its first seven days, because a wrong click cannot be undone. A collector that meets a missing month makes it
again. Collectors also prepare the next month ten days ahead.

## Brands

Logo, accent colour and custom domain per workspace. `WorkspaceBrands.OfAsync(workspace)` is the one place to ask; it returns nothing if the plan has no
`WhiteLabel`. It holds nothing secret. The dashboard, shared pages, mail and the sign-in page of a proven domain ask it.

- **Logo.** PNG, JPEG or WebP, recognised by content, never by name or type. The file is taken apart and written again from the parts a still
  picture needs: checksums must fit, remarks, profiles, animation and whatever follows the picture are dropped. SVG can carry scripts and is refused.
  It is served under a random version with `nosniff` and an empty, sandboxed content policy.
- **Colour.** It is mixed with black or white until it reaches 4.5 to 1 on page, card, control and its own light bar, in each theme. It replaces
  `--beam` and `--beam-wash` only; buttons and links stay blue as the design says. Mail uses it for button and links.
- **Domain.** Proved by the TXT record `_verify.<domain>` with a token of this workspace. No certificate is requested and no address is routed: the
  operator does that. Links in mail and to shared pages use the domain only after a person switches it on, because they would be dead until it is served.

## Data of a visitor

Everything hangs on the sessions with a distinct id. The tables are found in the catalogue: every table with `site_id` and `session_id` or
`visit_id` is exported and erased, so a new one is covered without being listed. Issues without errors go too. Receipts hold random ids only and go
after 14 days. The log says that a visitor was exported or erased and how many rows, never who. The page sends the id in the body of
a form and not in the address, against the usual rule, because addresses end up in logs and histories.

Recordings, clicks and page pictures are covered the same way. Recordings that somebody saved follow the plan and the site as well: nothing is
kept longer than the promise. A workspace above its limit is not recorded either.

Events that wait on the disk of a collector at that moment are stored afterwards; the person is then found again.

## Operations

Every collector writes its state to `collector_reports` every ten seconds. It opens no port and has no new secret. Its id lives in the spool
directory, because the events on that disk are what matters after a restart. `plans` and `collector_reports` hold nothing of a workspace and are the
two new tables without row security.

Partitions are always locked in the order they were created, by the writer, by erasing and by exports, because a new month locks them in that order.

## Rejected

- Counting from the table of events: slow, and wrong after erasing.
- A counter in the collector's memory: lost in a crash, or counted twice.
- Detaching partitions concurrently: impossible inside a function, and the web role must not own tables.
- A library for pictures: the good ones have a paid licence or native code, and we only need to refuse and to strip.
