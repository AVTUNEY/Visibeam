# Behaviour and conversion

What visitors do, whether they convert and whether they return.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| B1 | Goal on a page or an event, with wildcards: converted visitors out of all visitors | `goals/getGoal.ts` | M3 | planned |
| B2 | Goal over time, by first activity | `goals/getGoal.ts` (`getGoalChart`) | M3 | planned |
| B3 | Goal summary: completions and median time to convert | `getGoalSummary` | M3 | planned |
| B4 | Goal breakdown by device, browser, OS or country | `getGoalBreakdown` | M3 | planned |
| B5 | Funnel of pages and events in order within a window, with property conditions per event step | `funnels/getFunnel.ts` | M3 | planned |
| B6 | Strict funnel: each step must be the very next action | `getFunnel.ts` (`strict`) | M3 | planned |
| B7 | Funnel over time, by entry | `getFunnelChart` | M3 | planned |
| B8 | Median time between steps and for the whole funnel | `getFunnelTimes` | M3 | planned |
| B9 | Funnel breakdown by session attribute | `getFunnelBreakdown` | M3 | planned |
| B10 | Saved goals and funnels: create, rename, edit, delete, list with headline results | `queries/prisma/report.ts`, `api/websites/[websiteId]/{goals,funnels}` | M3 | planned |
| B11 | Journeys of 2 to 7 steps with optional start and end | `journeys/getJourney.ts` | M3 | planned |
| B12 | Retention by day of first visit, up to 31 days | `retention/getRetention.ts` | M3 | planned |
| B13 | Recorder switched on per site: replay, heatmap, sample rates, masking level, maximum length, blocked elements | `lib/recorder.ts`, `api/websites/[websiteId]/recorder` | M5 | planned |
| B14 | Record replays in compressed chunks with size limits and a signed session token | `api/record/route.ts`, `recorder/index.js` | M5 | planned |
| B15 | Replay list with search, filters and minimum length | `replays/getSessionReplays.ts` | M5 | planned |
| B16 | Player with timeline, speed, skip inactivity and activity list | `websites/[websiteId]/replays` | M5 | planned |
| B17 | Masking of input and text, moderate and strict | `recorder/index.js` | M5 | planned |
| B18 | Saved replays with a name. Our addition: they are kept when others expire | `queries/prisma/sessionReplay.ts` | M5 | planned |
| B19 | Replays of a session from its profile | `api/websites/[websiteId]/sessions/[sessionId]/replays` | M5 | planned |
| B20 | Click heatmap per page over a page snapshot | `heatmap/getHeatmap.ts` | M5 | planned |
| B21 | Scroll-depth heatmap | `heatmap/getHeatmap.ts` (`scroll`) | M5 | planned |
| B22 | Heatmap page list with counts, filters and segments | `heatmap/getHeatmap.ts` | M5 | planned |
| B23 | Clicks and scrolls sent by the recorder on their own, so heatmaps work without replay | `recorder/index.js`, `api/record` (`heatmap`) | M5 | planned |
