# ADR-0011: Alerts, scheduled reports and mail

Status: proposed, 2026-12-13

## Context

Rules and schedules must run in the background, survive restarts, work with several web hosts, and reach every workspace without opening the tenant
boundary. Mail must be possible without choosing a provider yet.

## Decision

1. **The database is the queue.** A rule and a schedule carry the moment they are due. Every web host looks every 30 seconds, takes a row with
   `for update skip locked`, records the result and moves the moment on in one transaction. Unique indexes are the second guard: one alert per rule
   and window, one scheduled report per schedule and period. No other service is needed.
2. **Windows are judged once, when they are over.** Five minutes are left for events on their way. A rule "above 500 in a day" therefore speaks after
   midnight and not at the moment of the 501st visitor. Judging a running window would need another definition of "below" and "unusual".
3. **Three functions find the work of all workspaces** and return ids only: `rules_to_check`, `rules_to_notify`, `reports_to_send`. They run as the
   owner, whose policies on the tables show only rows that can be due. Everything else happens in a `TenantSession` of that workspace.
4. **Recipients are ids of members.** Addresses are looked up when a letter is written, so who leaves the workspace gets nothing more.
5. **`IMailSender` writes files.** A provider is another implementation. Ids of letters are derived from what they report, so a repeated run
   replaces a letter instead of adding one. With a real provider a crash between sending and recording can repeat a letter; it never loses one.
6. **A site that is moving or being reset waits**: its rules and reports stay due until its data is complete.
7. **Unsubscribe links are signed** with a key made by the migration and kept in `installation`, so that all hosts accept them and they survive new
   data protection keys. They name one subscription of one person, do not expire, and change something only through POST.

## Consequences

- An alert is up to five and a half minutes late for an hour, and a day for a daily rule.
- Alerts that could not be sent for a day are only listed on the site.
- The signing key is part of the database and of its backups. Whoever has them can unsubscribe members, nothing else.
