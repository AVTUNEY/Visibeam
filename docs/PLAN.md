# Plan

Read `CLAUDE.md` first. This file says where the work stands and what comes next. Feature status is in `docs/parity/`.

## Milestones

| | Milestone | Done when | State |
|---|---|---|---|
| M0 | Rules, skills, inventory, architecture ADRs, solution skeleton, local check script | Builds clean; the inventory covers every reference page and endpoint | done |
| M1 | Vertical slice: tracker, collector, storage, sign-in, workspace, one site, overview, design system | A real test page produces correct numbers on a polished overview; differential harness running | in progress |
| M2 | Core analytics: events, properties, sessions, realtime, compare, breakdown, filters, segments, cohorts, annotations, export | Shared reports match the reference or the differences are documented | not started |
| M3 | Goals, funnels, journeys, retention, UTM, revenue, attribution, links, pixels | Same | not started |
| M4 | Boards, dashboard, share links, "what changed", alerts, scheduled reports | End-to-end tests pass, including share isolation | not started |
| M5 | Replay, heatmaps, web vitals, error tracking | Masking verified; recorder adds no visible slowdown to the test page | not started |
| M6 | Teams, roles, API keys, two-factor, SSO, admin, audit log, plans and metering, white label | Cross-tenant test suite passes | not started |
| M7 | REST API with OpenAPI, .NET and TypeScript clients, MCP server, importer, integration interfaces | Imported history reports the same numbers | not started |
| M8 | Localisation, performance, security review, accessibility, documentation, production compose file | Every parity row is done or deferred with a reason; a fresh clone starts by following the README alone | not started |

### M1 progress

Done, with tests:

1. Ingestion library: payloads, enrichment, channels, visitor identity, queue, spool (`docs/modules/Visibeam.Ingestion.md`).
2. Storage: schema, migrations, row-level security, set-up, sign-in, workspaces, sites, event writer (`docs/modules/Visibeam.Storage.md`).
3. Collector host, tested over HTTP including a database outage (`docs/modules/Visibeam.Collector.md`).

Next, in this order:

1. Reports in `Visibeam.Analytics`: headline numbers with comparison, series, lists, channels, active visitors, and `FilterSql`. The range
   includes its start and excludes its end; hour buckets are real instants, so a repeated hour in autumn stays two buckets.
2. Tracker in TypeScript under 3 KB gzipped, served by the collector, with browser tests. Event ids are created once and reused on retry.
3. Conformance harness: scratch copy of the reference in Docker, self-test, then the M1 reports. Expect differences at visit boundaries
   (D1), identity (D2), channels (D7) and repeated hours; check each by hand.
4. Design: `docs/design/`, spike of `BlazorBlueprint.Primitives` (ADR-0007), tokens, gallery at `/design`.
5. Web host: set-up, sign-in, site list, shell, overview, then one complex report. Screenshots in both themes at three widths.
6. `docker-compose.yml`, `scripts/dev.sh`, demo data seeder, test page, load test, README.

Not verified yet: throughput and latency targets, browser and device names against the reference, place lookup with a real database file.

Finish a milestone before starting the next. Before accepting one, run the `independent-review` skill in a fresh subagent.
Design system, architecture and M1 are done in the main session; from M2 independent reports may go to subagents with their own files.

## Out of bounds without asking the owner

Pushing anywhere except the private `origin` repository, making it public, publishing, deploying, buying, creating accounts, real email, real credentials, and changes in the read-only folders
(`../reference-source`, `../Kong.NET`). The reference product runs only from a scratch copy.

## Local ports

Web 5180, collector 5181, PostgreSQL 5433. Ports 5000 and 7000 are taken by macOS.

## Blocked or waiting for the owner

- Review of the **proposed** entries in `docs/DEVIATIONS.md`.
- Product name: may change; it lives in `Branding` configuration only.
