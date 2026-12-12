# ADR-0001: Architecture baseline

Status: accepted (M0).

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | .NET 10 (LTS), packages on their 10.x line | EF Core 11 and its provider target .NET 11 only |
| 2 | One solution, two hosts: `Visibeam.Collector` for ingestion, `Visibeam.Web` for dashboard, API and MCP | They scale separately; a slow report cannot block ingestion |
| 3 | Projects and their allowed references as in `docs/CODING.md` §1, checked by a test over the project files | One-way dependencies without another package |
| 4 | PostgreSQL 17. EF Core for accounts and configuration, hand-written SQL through Npgsql for events and reports | Reports need exact control of SQL and plans |
| 5 | Events partitioned by month | Retention drops partitions or small ranges; recent queries touch few partitions |
| 6 | Event storage behind `IEventStore`, report queries in one project | A columnar store can replace both without touching the hosts |
| 7 | Blazor Web App: static rendering for sign-in, set-up and shares; Interactive Server for the dashboard | See ADR-0006 |
| 8 | Apache ECharts behind our own typed components | See ADR-0007 |
| 9 | Trimming analysers on for `Domain` and `Ingestion` only | Keeps the hot path free of reflection. The collector references EF Core through `Storage`, so trimming it is revisited in M8 with measurements |

Further decisions: 0002 durability, 0003 visitor identity, 0004 tenancy, 0005 event schema, 0006 web host, 0007 interface libraries.

## Rejected

- **One host.** Simpler to run, but report load and ingestion would share thread pool, memory and deployments.
- **A message broker in front of storage.** One more system for every self-hosted customer. ADR-0002 gets the guarantee without it.
