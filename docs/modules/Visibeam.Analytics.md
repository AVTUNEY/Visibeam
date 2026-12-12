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
| `SiteActivityQuery` | First and last event, visitors of the last five minutes |

**Invariants.** Every query takes a `TenantSession` and a `ReportScope`. `ReportSql` numbers the parameters; only closed sets of names from
`FieldSql` and the unit names are written into SQL. The result of a list does not depend on row order: ties are broken by value.
Minutes and hours are grouped by moment and days, months and years by local date, so that no event misses its bucket when a zone changes its
clock at midnight or by half an hour (`BucketSql`).

`HeadlineSql` holds the one definition of the headline numbers in SQL; `HeadlineQuery`, `BreakdownQuery` and `ChangeQuery` all use it. `DimensionSql`
gives the expression and join of a field, so that a list, a breakdown and a filter agree about its values. `ValueSelection.Names` passes the
viewer's names for codes into the query, so that searching and sorting follow what is on the screen.
