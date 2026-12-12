# Site analytics

What is happening on a site. Definitions are in `docs/metrics.md`.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| S1 | Headline numbers: visitors, visits, page views, bounce rate, visit duration | `queries/sql/getWebsiteStats.ts` | M1 | planned |
| S2 | Comparison of the headline numbers with the previous period or the year before; an unfinished period is compared like for like | `lib/date.ts` (`getCompareDate`) | M1 | planned |
| S3 | Page views and visitors over time by minute, hour, day, month or year, in the viewer's time zone | `pageviews/getPageviewStats.ts`, `sessions/getSessionStats.ts` | M1 | planned |
| S4 | Date ranges: rolling, calendar, all time, custom; step to the previous or next period | `lib/date.ts`, `WebsiteControls.tsx` | M1 | planned |
| S5 | Top pages by path, path with query, title | `pageviews/getPageviewMetrics.ts` | M1 | planned |
| S6 | Entry and exit pages | `pageviews/getPageviewMetrics.ts` | M1 | planned |
| S7 | Referrers, and referrers grouped by known brand | `getPageviewMetrics.ts`, `GROUPED_DOMAINS` | M1 (list), M2 (groups) | planned |
| S8 | Channels: direct, paid ads, referral, affiliate, SMS, AI assistants, search, social, email, shopping, video | `getChannelMetrics.ts` | M1 | planned |
| S9 | Browsers, operating systems, devices, screens | `sessions/getSessionMetrics.ts` | M1 | planned |
| S10 | Countries, regions, cities, languages | `sessions/getSessionMetrics.ts` | M1 | planned |
| S11 | Hostnames, tags, query strings | `getPageviewMetrics.ts` | M2 | planned |
| S12 | World map | `components/metrics/WorldMap.tsx` | M1 | planned |
| S13 | Expanded lists with search, paging, sorting and visits, views, bounce and duration per row | `pageviews/getPageviewExpandedMetrics.ts`, `sessions/getSessionExpandedMetrics.ts`, `events/getEventExpandedMetrics.ts`, `getChannelExpandedMetrics.ts` | M2 | planned |
| S14 | Weekly traffic by weekday and hour | `getWeeklyTraffic.ts` | M2 | planned |
| S15 | Active visitors in the last five minutes | `getActiveVisitors.ts` | M1 | planned |
| S16 | Realtime: last 30 minutes with live activity, pages, referrers, countries, refreshed every ten seconds | `getRealtimeData.ts`, `api/realtime` | M2 | planned |
| S17 | Event totals, unique event names, events over time by name | `events/getWebsiteEventStats.ts`, `events/getEventStats.ts` | M2 | planned |
| S18 | Event log with search and paging | `events/getWebsiteEvents.ts` | M2 | planned |
| S19 | Event properties: names, fields, values, totals | `events/getEventDataProperties.ts`, `getEventDataFields.ts`, `getEventDataValues.ts`, `getEventDataStats.ts` | M2 | planned |
| S20 | Property charts by type: values over time, numeric statistics, dates, list items | `events/getEventData{Property,Numeric,Date,Array}Series.ts`, `getEventDataNumericStats.ts` | M2 | planned |
| S21 | Event property pivot table | `events/getEventDataPivot.ts` | M2 | planned |
| S22 | Sessions list with search, and session totals | `sessions/getWebsiteSessions.ts`, `getWebsiteSessionStats.ts` | M2 | planned |
| S23 | Session profile: device, place, first referrer, visits, views, events, time, activity and properties | `sessions/getWebsiteSession.ts`, `getSessionActivity.ts`, `getSessionData.ts` | M2 | planned |
| S24 | Link sessions of the same distinct ID | `sessions/getLinkedSessionIds.ts`, `getLinkedDistinctIds.ts` | M2 | planned |
| S25 | Session properties: the same charts, statistics and pivot as event properties | `sessions/getSessionData*.ts` | M2 | planned |
| S26 | Compare page: chart and tables for two periods with change per row | `websites/[websiteId]/compare` | M2 | planned |
| S27 | Breakdown: headline numbers by any combination of dimensions | `breakdown/getBreakdown.ts` | M2 | planned |
| S28 | Site list with sparklines and visitor totals; search; favicon | `getWebsiteListCharts.ts`, `api/websites/charts` | M1 (list), M2 (sparklines) | planned |
| S29 | First and last recorded event of a site | `getWebsiteDateRange.ts` | M1 | planned |
