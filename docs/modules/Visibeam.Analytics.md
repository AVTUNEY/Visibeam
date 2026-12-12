# Visibeam.Analytics

**Purpose.** Report queries: hand-written, parameterised SQL over events, returning typed results. Definitions are in `docs/metrics.md`.

**Depends on.** `Visibeam.Domain`, `Visibeam.Storage`.

| Query | Answers |
|---|---|
| `HeadlineQuery` | Visitors, visits, views, bounces, time |
| `SeriesQuery` | Visitors and views per calendar bucket, with empty buckets filled by PostgreSQL in the viewer's time zone |
| `ListQuery` | Pages, entry and exit pages, referrers, channels, devices, places and more, by visitors |
| `Events/*` | Totals, series and names of custom events, for all or one name, and the log of events and views |
| `Properties/*` | Names, values, values over time, number statistics, date distribution and table of the properties of events or visitors, chosen by `PropertySubject` |
| `SiteTrendQuery` | Visitors of every site of a workspace, per half day and in total, in one query |
| `SessionTotalsQuery`, `SessionListQuery` | Totals and the paged, searchable list of sessions |
| `SessionProfileQuery`, `SessionEventsQuery`, `SessionPropertiesQuery`, `LinkedSessionsQuery` | One session: facts, activity with properties, its own properties, other sessions of its identity. They take ids instead of a scope, because a profile has no range |
| `WeeklyQuery` | Visitors by weekday and hour |
| `RecentEventsQuery` | The latest events of a range; `RealtimeWindow` is the range of the realtime page |
| `SiteActivityQuery` | First and last event, visitors of the last five minutes |

**Invariants.** Every query takes a `TenantSession` and a `ReportScope`. `ReportSql` numbers the parameters; only closed sets of names from
`FieldSql` and the unit names are written into SQL. The result of a list does not depend on row order: ties are broken by value.
Minutes and hours are grouped by moment and days, months and years by local date, so that no event misses its bucket when a zone changes its
clock at midnight or by half an hour (`BucketSql`).
A query that reads `event_properties` or `revenue` names `events` first. Creating a month of partitions locks the tables in that order, and the
opposite order can end in a deadlock.

**Properties.** `PropertySource` gives events and visitors the same columns, so every query works for both. A value of an event belongs to the moment
of the event; a value of a visitor belongs to the visitor's first matching event in the range. `PropertyTableQuery` returns a page of rows with all
their properties; the page decides which become columns.
