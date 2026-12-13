# Plan

Read `CLAUDE.md` first. This file says where the work stands and what comes next. Feature status is in `docs/parity/`.

## Milestones

| | Milestone | Done when | State |
|---|---|---|---|
| M0 | Rules, skills, inventory, architecture ADRs, solution skeleton, local check script | Builds clean; the inventory covers every reference page and endpoint | done |
| M1 | Vertical slice: tracker, collector, storage, sign-in, workspace, one site, overview, design system | A real test page produces correct numbers on a polished overview; differential harness running | done 2026-12-13 |
| M2 | Core analytics: events, properties, sessions, realtime, compare, breakdown, filters, segments, cohorts, annotations, export | Shared reports match the reference or the differences are documented | done 2026-12-13, except the rows marked partial in `docs/parity` |
| M3 | Goals, funnels, journeys, retention, UTM, revenue, attribution, links, pixels | Same | built 2026-12-13, independent review open |
| M4 | Boards, dashboard, share links, "what changed", alerts, scheduled reports | End-to-end tests pass, including share isolation | in progress |
| M5 | Replay, heatmaps, web vitals, error tracking | Masking verified; recorder adds no visible slowdown to the test page | done |
| M6 | Teams, roles, API keys, two-factor, SSO, admin, audit log, plans and metering, white label | Cross-tenant test suite passes | in progress |
| M7 | REST API with OpenAPI, .NET and TypeScript clients, MCP server, integration interfaces | Both clients and the MCP server pass the cross-tenant tests | API, clients and MCP server built |
| M8 | Localisation, performance, security review, accessibility, documentation, production compose file | Every parity row is done or deferred with a reason; a fresh clone starts by following the README alone | not started |

### M1 progress

Done, with tests:

1. Ingestion library, storage with row-level security, and collector host, tested over HTTP including a database outage.
2. Ranges, filters and the overview queries.
3. Tracker, 2.1 KB gzipped, tested in Chromium, WebKit and Firefox.
4. Design system (`docs/design/`, gallery at `/design`), ADR-0007.
5. First-run set-up, sign-in, site list, tracking code, and the overview in English and Georgian, both themes, 390 to 2560 px.
6. Conformance harness (`docs/modules/Visibeam.Conformance.md`): 58 cases against the reference, no undeclared difference.
7. Demo data on `docker compose up`, and a load generator.
8. `docker compose up` from a fresh clone, `scripts/dev.sh`, README.

The independent review of M1 found 15 problems. All were fixed with tests on 2026-12-13; the speed of very large sites moved to M8.

First in M2: one complex report (breakdown) on the same design system, then rename, delete and reset for sites.

Waiting for the owner: review of the Georgian texts in `src/Visibeam.Web/Resources/Text.ka.resx`.

Finish a milestone before starting the next. Before accepting one, run the `independent-review` skill in a fresh subagent.
Design system, architecture and M1 are done in the main session; from M2 independent reports may go to subagents with their own files.

## Out of bounds without asking the owner

Pushing anywhere except the private `origin` repository, making it public, publishing, deploying, buying, creating accounts, real email, real credentials, and changes in the read-only folders
(the reference source, `../Kong.NET`). The reference product runs only from a scratch copy.

## Local ports

Web 5180, collector 5181, PostgreSQL 5433. Ports 5000 and 7000 are taken by macOS.

## Decided by the owner

- No importer from other products (2026-12-13).
- The reference product is never named on GitHub (2026-12-13).
- Speed work beyond what M1 already has waits for M8 (2026-12-13). Until then the overview may miss its target on very large sites.

## Blocked or waiting for the owner

- Product name: may change; it lives in `Branding` configuration only.
