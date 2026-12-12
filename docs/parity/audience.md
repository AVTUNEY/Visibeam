# Audience and filters

Who the numbers are about.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| A1 | Filter by path, title, query, referrer, hostname, tag, event and the UTM fields. Our addition: true entry and exit page filters; in the reference they match any page of the visit (D8) | `lib/constants.ts` (`FILTER_COLUMNS`) | M1 (core), M2 (all) | planned |
| A2 | Filter by browser, OS, device, language, country, region, city and distinct ID. Our addition: screen | `FILTER_COLUMNS` | M1 (core), M2 (all) | planned |
| A3 | Text operators: is, is not, contains, does not contain, matches pattern, does not match pattern; several values for is and is not | `lib/prisma.ts` (`mapFilter`) | M1 (is, is not, contains), M2 (all) | planned |
| A4 | Property operators by type: numbers with comparisons, dates before and after, yes or no, list contains | `lib/prisma.ts` (`getEventPropertyFilterQuery`) | M2 | planned |
| A5 | Filter by event property and by session property | `lib/params.ts` | M2 | planned |
| A6 | Match all or any of the filters | `match` parameter | M2 | planned |
| A7 | Several filters on the same field | numbered parameters, `lib/params.ts` | M2 | planned |
| A8 | Exclude bounces | `getExcludeBounceQuery` | M2 | planned |
| A9 | Value suggestions while filtering | `getValues.ts`, `api/websites/[websiteId]/values` | M2 | planned |
| A10 | Segments: saved filter sets | `queries/prisma/segment.ts` | M2 | planned |
| A11 | Cohorts: visitors who did an action in a date range, with filters | `getCohortQuery`, `websites/[websiteId]/cohorts` | M2 | planned |
| A12 | The whole view in the URL: range, filters, segment, comparison | `components/hooks/useFilterParameters.ts` | M1 | planned |
| A13 | Click a row or chart bar to filter or drill down | `components/hooks/useBarDrillDown.ts` | M1 | planned |
