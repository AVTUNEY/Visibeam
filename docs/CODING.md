# Coding guide

`CLAUDE.md` has the short rules. This file has the reasoning, the layouts and examples.
`tests/Visibeam.Architecture.Tests` checks the rules listed in its module doc; the rest is for review.

## 1. Dependency direction

```
Domain ◄── Ingestion ◄─────────────── Collector (host)
  ▲  ▲        ▲                          │
  │  └──── Storage ◄── Analytics         │
  │           ▲            ▲             │
  │           └────────────┼─────────────┘
  │                        │
  └── Components ◄──────── Web (host) ──► Domain, Storage, Analytics, Components
```

| Project | Holds | May reference |
|---|---|---|
| `Visibeam.Domain` | Entities, identifiers, date ranges, filters, roles, results, branding | nothing |
| `Visibeam.Ingestion` | Payload validation, enrichment, visitor identity, queue, spool, `IEventStore` | Domain |
| `Visibeam.Storage` | EF Core model, migrations, `TenantSession`, event writer | Domain, Ingestion |
| `Visibeam.Analytics` | Report queries and their results | Domain, Storage |
| `Visibeam.Components` | Design system: tokens, controls, charts. No data access | Domain |
| `Visibeam.Collector` | Ingestion host | Domain, Ingestion, Storage |
| `Visibeam.Web` | Dashboard, API, MCP host | Domain, Storage, Analytics, Components |

- `clients/` holds packages for customers. They reference nothing, and nothing in `src` references them.
- No cycles and no upward references. Only the two hosts wire dependency injection together.
- The web host never references `Ingestion`, and the collector never references `Analytics`, so a slow report cannot
  reach the ingestion path.
- `Domain`, `Ingestion`, `Storage` and `Analytics` do not reference ASP.NET Core.

## 2. Two kinds of code

| | Hot path | Cold path |
|---|---|---|
| Where | `Collector`, `Ingestion`, the event writer in `Storage` | Everything else |
| Priority | Throughput and low allocation, measured | Readability |
| Allowed | Spans, pooling, structs, frozen lookups | LINQ, records, plain collections, `async` everywhere |

Hot-path tricks in cold code make it harder to read and gain nothing there.

## 3. Folder templates

Module (a folder inside any library project):

```
<Feature>/
  <Feature>.cs or <Feature>Service.cs   entry point
  <Feature>Request.cs                   input record
  <Feature>Result.cs                    output record or typed result
  <Feature><Concern>.cs                 one file per extra concern
```

Report (`src/Visibeam.Analytics/<Report>/`):

```
<Report>Query.cs     SQL and mapping, takes a TenantSession and a ReportScope
<Report>Result.cs    the typed result
```

Page (`src/Visibeam.Web/Features/<Area>/`):

```
<Page>Page.razor     route, layout and states
<Page>View.razor     presentation from a typed model, rendered by bUnit tests
<Page>Loader.cs      loads the model; no markup
```

Component (`src/Visibeam.Components/<Group>/`): `Vb<Name>.razor`, `Vb<Name>.razor.css`, and an entry in the gallery.

Tests mirror the source folder: `tests/Visibeam.<Project>.Tests/<Feature>/<Type>Tests.cs`.

## 4. Naming

- Types are nouns, methods are verbs. Booleans read as questions: `IsEnabled`, `HasFilters`.
- Tests describe behaviour: `Assign_StartsNewVisit_AfterThirtyMinutesOfInactivity`.
- Domain words: workspace, member, site, visitor, session, visit, event, page view, segment, cohort, share.
- A **session** is one pseudonymous visitor fingerprint in one salt period. A **visit** is a run of activity inside it.

## 5. Errors and results

- Validation, authentication, quota and "not found" return typed results. Callers cannot ignore them by accident.
- Exceptions mean a bug or an I/O failure. They are caught at the request pipeline, the circuit error boundary and
  background loops, where they are logged and turned into a response that reveals nothing internal.

## 6. Change discipline

- Search for an existing helper before writing one. Move it to a shared place on the second use, not the first.
- A change to a metric definition, the tenant boundary, the collection payload or a public API needs an ADR.
- Logging uses `[LoggerMessage]` with stable event ids. Ranges are listed per module doc.
- Source generators do not honour `init`: the configuration binder skips `init` properties, and the JSON reader loses their default
  values. Options classes use `set`, and an optional JSON field is nullable and handled where it is read.
- Tests are deterministic: `FakeTimeProvider`, fixed seeds, no network outside the conformance tests.
