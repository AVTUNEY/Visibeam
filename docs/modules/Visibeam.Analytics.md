# Visibeam.Analytics

**Purpose.** Report queries: hand-written, parameterised SQL over events, returning typed results. Definitions are in `docs/metrics.md`.

**Depends on.** `Visibeam.Domain`, `Visibeam.Storage`.

| Query | Answers |
|---|---|
| `HeadlineQuery` | Visitors, visits, views, bounces, time |
| `SeriesQuery` | Visitors and views per calendar bucket, with empty buckets filled by PostgreSQL in the viewer's time zone |
| `ListQuery` | Pages, entry and exit pages, referrers, channels, devices, places and more, by visitors |
| `BreakdownQuery` | All headline numbers for each value of one field, or each combination of several; searched, sorted, paged, or streamed whole |
| `ChangeQuery` | The same for two periods, joined by value |
| `Events/*` | Totals, series and names of custom events, for all or one name, and the log of events and views |
| `Properties/*` | Names, values, values over time, number statistics, date distribution and table of the properties of events or visitors, chosen by `PropertySubject`; `PropertyValueQuery` finds values by typing |
| `SiteTrendQuery` | Visitors of every site of a workspace, per half day and in total, in one query |
| `SessionTotalsQuery`, `SessionListQuery` | Totals and the paged, searchable list of sessions |
| `SessionProfileQuery`, `SessionEventsQuery`, `SessionPropertiesQuery`, `LinkedSessionsQuery` | One session: facts, activity with properties, its own properties, other sessions of its identity. They take ids instead of a scope, because a profile has no range |
| `Explaining/*` | What explains the movement of a headline number: `MovementQuery` counts the values of a field in both periods, `Explainer` decides what stands out |
| `Alerts/*` | Numbers of many windows in one query, and which of them fire. The preview and the background check use the same code |
| `WeeklyQuery` | Visitors by weekday and hour |
| `RecentEventsQuery` | The latest events of a range; `RealtimeWindow` is the range of the realtime page |
| `GoalQuery`, `FunnelQuery` | Totals, series by first activity or entry, and split of a goal or a funnel |
| `JourneyQuery` | Paths of visits, and the places and moves of their picture |
| `RetentionQuery` | Visitors by day of first activity, and how many came back on each later day |
| `Revenue/*` | Totals, currencies, events, series, lists and buyers of one currency. `RevenueSql` selects the orders of matching visitors |
| `AttributionQuery` | Visitors who reached a goal, and the first or last click credited for it |
| `Vitals/*` | Percentiles and ratings of the web vitals: in total, over time, by one field |
| `Errors/*` | Totals, series and values of errors; issues; occurrences of one issue and one occurrence whole |
| `Recording/*` | The list of recordings, one recording with its content and moments; pages, clicks, elements, scroll depth and widths of heatmaps |
| `SiteActivityQuery` | First and last event, visitors of the last five minutes |

**Invariants.** Every query takes a `TenantSession` and a `ReportScope`. `ReportSql` numbers the parameters; only closed sets of names from
`FieldSql` and the unit names are written into SQL. The result of a list does not depend on row order: ties are broken by value.
Minutes and hours are grouped by moment and days, months and years by local date, so that no event misses its bucket when a zone changes its
clock at midnight or by half an hour (`BucketSql`).

`HeadlineSql` holds the one definition of the headline numbers in SQL; `HeadlineQuery`, `BreakdownQuery` and `ChangeQuery` all use it. `DimensionSql`
gives the expression and join of a field, so that a list, a breakdown and a filter agree about its values. `ValueSelection.Names` passes the
viewer's names for codes into the query, so that searching and sorting follow what is on the screen.

A query that reads `event_properties` or `revenue` names `events` first. Creating a month of partitions locks the tables in that order, and the
opposite order can end in a deadlock.

**Funnels.** `FunnelSql` reads the events that match any step once and walks them with one window function per step in the order of time, so the cost
grows with the number of events and not with the pairs of them. A strict funnel reads every event of the visitors who entered. `StepSql` holds
the one definition of a step, for goals too.

**Other tables.** `vitals` and `error_occurrences` have the context columns of `events`. A query reads them `as events` and uses `ReportSql.Matching`.

**Properties.** `PropertySource` gives events and visitors the same columns, so every query works for both. A value of an event belongs to the moment
of the event; a value of a visitor belongs to the visitor's first matching event in the range. `PropertyTableQuery` returns a page of rows with all
their properties; the page decides which become columns.
