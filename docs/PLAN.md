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
