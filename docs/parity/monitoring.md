# Monitoring

What is slow and what is broken.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| M1 | Collect LCP, INP, CLS, FCP and TTFB per page view, including single-page navigation | `tracker/index.ts` (`initPerformance`) | M5 | planned |
| M2 | Web vitals at p50, p75 and p95 with good and poor thresholds | `performance/getPerformanceStats.ts`, `WEB_VITALS_THRESHOLDS` | M5 | planned |
| M3 | Web vitals over time | `performance/getPerformanceChart.ts` | M5 | planned |
| M4 | Web vitals by page, title, device, browser and more | `performance/getPerformanceMetrics.ts` | M5 | planned |
| M5 | Capture uncaught errors, rejected promises and reported exceptions with tags, release and environment | `tracker/errors.ts` | M5 | planned |
| M6 | Scrub secrets from error text; limits on size and rate per site | `tracker/error-utils.ts`, `lib/errors/normalize.ts`, `errors/store.ts` | M5 | planned |
| M7 | Group errors into issues by fingerprint or stack | `lib/errors/normalize.ts` | M5 | planned |
| M8 | Issue list with occurrences, affected visits, first and last seen, filters and search | `errors/query.ts` | M5 | planned |
| M9 | Issue status: unresolved, resolved, ignored. The reference leaves a resolved issue resolved when it returns; ours reopens it | `lib/errors/contracts.ts`, `api/websites/[websiteId]/errors/[issueId]` | M5 | planned |
| M10 | Issue detail: occurrences over time, stack frames, tags, environment, linked replay | `errors/query.ts` (`getErrorEvent`) | M5 | planned |
| M11 | Error totals for a range | `errors/query.ts` (`getErrorStats`) | M5 | planned |
| M12 | Values for error filters: release, environment, browser, page | `errors/query.ts` (`getErrorValues`) | M5 | planned |
