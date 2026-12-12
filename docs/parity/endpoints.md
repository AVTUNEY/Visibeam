# Endpoints

Every route handler of the reference and the inventory rows that cover it. These are capabilities to cover, not URLs to copy.

| Reference file under `src/app` | Rows |
|---|---|
| `(collect)/p/[slug]/route.ts` | G11 |
| `(collect)/q/[slug]/route.ts` | G9 |
| `(compat)/compat/api/reports/[reportId]/route.ts` | P4 |
| `(compat)/compat/api/reports/attribution/route.ts` | P4 |
| `(compat)/compat/api/reports/breakdown/route.ts` | P4 |
| `(compat)/compat/api/reports/funnel/route.ts` | P4 |
| `(compat)/compat/api/reports/goal/route.ts` | P4 |
| `(compat)/compat/api/reports/heatmap/route.ts` | P4 |
| `(compat)/compat/api/reports/journey/route.ts` | P4 |
| `(compat)/compat/api/reports/performance/route.ts` | P4 |
| `(compat)/compat/api/reports/retention/route.ts` | P4 |
| `(compat)/compat/api/reports/revenue/route.ts` | P4 |
| `(compat)/compat/api/reports/route.ts` | P4 |
| `(compat)/compat/api/reports/utm/route.ts` | P4 |
| `(compat)/compat/api/websites/[websiteId]/reports/route.ts` | P4 |
| `.well-known/vercel/flags/route.ts` | P20 |
| `api/2fa/disable/route.ts` | U9 |
| `api/2fa/setup/cancel/route.ts` | U9, U10 |
| `api/2fa/setup/confirm/route.ts` | U9, U10 |
| `api/2fa/setup/initiate/route.ts` | U9, U10 |
| `api/2fa/status/route.ts` | U9 |
| `api/2fa/verify/route.ts` | U9, U10, U11 |
| `api/admin/2fa/global/route.ts` | U12 |
| `api/admin/teams/[teamId]/2fa/route.ts` | U12 |
| `api/admin/teams/route.ts` | U19 |
| `api/admin/users/[userId]/2fa/route.ts` | U12 |
| `api/admin/users/route.ts` | U18 |
| `api/admin/websites/route.ts` | U20 |
| `api/auth/login/route.ts` | U1 |
| `api/auth/logout/route.ts` | U1 |
| `api/auth/sso/route.ts` | U13 |
| `api/auth/subscription/route.ts` | U23 |
| `api/auth/verify/route.ts` | U1 |
| `api/batch/route.ts` | C19 |
| `api/boards/[boardId]/clone/route.ts` | W9 |
| `api/boards/[boardId]/route.ts` | W5 |
| `api/boards/[boardId]/shares/route.ts` | W12 |
| `api/boards/route.ts` | W5 |
| `api/dashboard/route.ts` | W10 |
| `api/heartbeat/route.ts` | P13 |
| `api/links/[linkId]/route.ts` | G9 |
| `api/links/[linkId]/shares/route.ts` | W12 |
| `api/links/charts/route.ts` | G13 |
| `api/links/route.ts` | G9 |
| `api/me/api-keys/[keyId]/route.ts` | U8 |
| `api/me/api-keys/route.ts` | U8 |
| `api/me/password/route.ts` | U16 |
| `api/me/route.ts` | U22, U15 |
| `api/me/teams/route.ts` | U22, U15 |
| `api/me/websites/route.ts` | U22, U15 |
| `api/pixels/[pixelId]/route.ts` | G11 |
| `api/pixels/[pixelId]/shares/route.ts` | W12 |
| `api/pixels/charts/route.ts` | G13 |
| `api/pixels/route.ts` | G11 |
| `api/realtime/[websiteId]/route.ts` | S16 |
| `api/record/route.ts` | B14, B23 |
| `api/scripts/telemetry/route.ts` | P19 |
| `api/send/route.ts` | C1 to C30 |
| `api/share/[slug]/route.ts` | W12, W13 |
| `api/share/id/[shareId]/route.ts` | W12 |
| `api/share/route.ts` | W12 |
| `api/teams/[teamId]/boards/route.ts` | W5, U4 |
| `api/teams/[teamId]/links/route.ts` | G9, U4 |
| `api/teams/[teamId]/pixels/route.ts` | G11, U4 |
| `api/teams/[teamId]/route.ts` | U4 |
| `api/teams/[teamId]/users/[userId]/route.ts` | U6, U5 |
| `api/teams/[teamId]/users/route.ts` | U6, U5 |
| `api/teams/[teamId]/websites/route.ts` | W1, U4 |
| `api/teams/join/route.ts` | U6 |
| `api/teams/route.ts` | U4 |
| `api/users/[userId]/route.ts` | U18 |
| `api/users/[userId]/teams/route.ts` | U18 |
| `api/users/[userId]/websites/route.ts` | U18 |
| `api/users/route.ts` | U18 |
| `api/websites/[websiteId]/active/route.ts` | S15 |
| `api/websites/[websiteId]/annotations/[annotationId]/route.ts` | W11 |
| `api/websites/[websiteId]/annotations/route.ts` | W11 |
| `api/websites/[websiteId]/attribution/route.ts` | G8 |
| `api/websites/[websiteId]/breakdown/route.ts` | S27 |
| `api/websites/[websiteId]/daterange/route.ts` | S29 |
| `api/websites/[websiteId]/errors/[issueId]/events/[eventId]/route.ts` | M10 |
| `api/websites/[websiteId]/errors/[issueId]/events/route.ts` | M10 |
| `api/websites/[websiteId]/errors/[issueId]/route.ts` | M9, M10 |
| `api/websites/[websiteId]/errors/[issueId]/values/route.ts` | M12 |
| `api/websites/[websiteId]/errors/route.ts` | M8 |
| `api/websites/[websiteId]/errors/stats/route.ts` | M11 |
| `api/websites/[websiteId]/errors/values/route.ts` | M12 |
| `api/websites/[websiteId]/event-data-pivot/array-series/route.ts` | S20 |
| `api/websites/[websiteId]/event-data-pivot/date-series/route.ts` | S20 |
| `api/websites/[websiteId]/event-data-pivot/numeric-series/route.ts` | S20 |
| `api/websites/[websiteId]/event-data-pivot/numeric-stats/route.ts` | S20 |
| `api/websites/[websiteId]/event-data-pivot/property-series/route.ts` | S20 |
| `api/websites/[websiteId]/event-data-pivot/route.ts` | S21 |
| `api/websites/[websiteId]/event-data/[eventId]/route.ts` | S19 |
| `api/websites/[websiteId]/event-data/events/route.ts` | S19 |
| `api/websites/[websiteId]/event-data/fields/route.ts` | S19 |
| `api/websites/[websiteId]/event-data/properties/route.ts` | S19 |
| `api/websites/[websiteId]/event-data/route.ts` | S19 |
| `api/websites/[websiteId]/event-data/stats/route.ts` | S19 |
| `api/websites/[websiteId]/event-data/values/route.ts` | S19 |
| `api/websites/[websiteId]/events/route.ts` | S18 |
| `api/websites/[websiteId]/events/series/route.ts` | S17 |
| `api/websites/[websiteId]/events/stats/route.ts` | S17 |
| `api/websites/[websiteId]/export/route.ts` | W17 |
| `api/websites/[websiteId]/funnels/[funnelId]/breakdown/route.ts` | B9 |
| `api/websites/[websiteId]/funnels/[funnelId]/chart/route.ts` | B7 |
| `api/websites/[websiteId]/funnels/[funnelId]/route.ts` | B10 |
| `api/websites/[websiteId]/funnels/[funnelId]/stats/route.ts` | B5 |
| `api/websites/[websiteId]/funnels/[funnelId]/times/route.ts` | B8 |
| `api/websites/[websiteId]/funnels/route.ts` | B10 |
| `api/websites/[websiteId]/funnels/stats/route.ts` | B5 |
| `api/websites/[websiteId]/goals/[goalId]/breakdown/route.ts` | B4 |
| `api/websites/[websiteId]/goals/[goalId]/chart/route.ts` | B2 |
| `api/websites/[websiteId]/goals/[goalId]/route.ts` | B10 |
| `api/websites/[websiteId]/goals/[goalId]/stats/route.ts` | B1 |
| `api/websites/[websiteId]/goals/[goalId]/summary/route.ts` | B3 |
| `api/websites/[websiteId]/goals/route.ts` | B10 |
| `api/websites/[websiteId]/goals/stats/route.ts` | B1 |
| `api/websites/[websiteId]/heatmaps/route.ts` | B20, B21, B22 |
| `api/websites/[websiteId]/journeys/route.ts` | B11 |
| `api/websites/[websiteId]/metrics/expanded/route.ts` | S13 |
| `api/websites/[websiteId]/metrics/route.ts` | S5 to S11 |
| `api/websites/[websiteId]/pageviews/route.ts` | S3 |
| `api/websites/[websiteId]/performance/chart/route.ts` | M3 |
| `api/websites/[websiteId]/performance/metrics/route.ts` | M4 |
| `api/websites/[websiteId]/performance/stats/route.ts` | M2 |
| `api/websites/[websiteId]/recorder/route.ts` | B13 |
| `api/websites/[websiteId]/replays/[replayId]/route.ts` | B16 |
| `api/websites/[websiteId]/replays/route.ts` | B15 |
| `api/websites/[websiteId]/replays/saved/[replayId]/route.ts` | B18 |
| `api/websites/[websiteId]/replays/saved/route.ts` | B18 |
| `api/websites/[websiteId]/reset/route.ts` | W3 |
| `api/websites/[websiteId]/retention/route.ts` | B12 |
| `api/websites/[websiteId]/revenue/chart/route.ts` | G4 |
| `api/websites/[websiteId]/revenue/metrics/route.ts` | G5 |
| `api/websites/[websiteId]/revenue/sessions/route.ts` | G6 |
| `api/websites/[websiteId]/revenue/stats/route.ts` | G3 |
| `api/websites/[websiteId]/route.ts` | W1 |
| `api/websites/[websiteId]/segments/[segmentId]/route.ts` | A10, A11 |
| `api/websites/[websiteId]/segments/route.ts` | A10, A11 |
| `api/websites/[websiteId]/session-data-pivot/route.ts` | S25 |
| `api/websites/[websiteId]/session-data/array-series/route.ts` | S25 |
| `api/websites/[websiteId]/session-data/date-series/route.ts` | S25 |
| `api/websites/[websiteId]/session-data/numeric-series/route.ts` | S25 |
| `api/websites/[websiteId]/session-data/numeric-stats/route.ts` | S25 |
| `api/websites/[websiteId]/session-data/properties/route.ts` | S25 |
| `api/websites/[websiteId]/session-data/property-series/route.ts` | S25 |
| `api/websites/[websiteId]/session-data/stats/route.ts` | S25 |
| `api/websites/[websiteId]/session-data/values/route.ts` | S25 |
| `api/websites/[websiteId]/sessions/[sessionId]/activity/route.ts` | S23 |
| `api/websites/[websiteId]/sessions/[sessionId]/properties/route.ts` | S23 |
| `api/websites/[websiteId]/sessions/[sessionId]/replays/route.ts` | B19 |
| `api/websites/[websiteId]/sessions/[sessionId]/route.ts` | S23, S24 |
| `api/websites/[websiteId]/sessions/route.ts` | S22 |
| `api/websites/[websiteId]/sessions/stats/route.ts` | S22 |
| `api/websites/[websiteId]/sessions/weekly/route.ts` | S14 |
| `api/websites/[websiteId]/shares/route.ts` | W12 |
| `api/websites/[websiteId]/stats/route.ts` | S1, S2 |
| `api/websites/[websiteId]/transfer/route.ts` | W4 |
| `api/websites/[websiteId]/utm/metrics/route.ts` | G1 |
| `api/websites/[websiteId]/values/route.ts` | A9 |
| `api/websites/charts/route.ts` | S28 |
| `api/websites/route.ts` | W1, S28 |
| `mcp/route.ts` | P5 |
