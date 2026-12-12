# Visibeam: engineering rules

Visibeam is a privacy-first web and product analytics platform in .NET 10 and Blazor, sold hosted and self-hosted.
Read `docs/PLAN.md` before starting any task. Details and examples are in `docs/CODING.md`.

## Priorities, in strict order
1. Tenant isolation and security
2. No lost or double-counted events
3. Correct metrics
4. Visitor privacy
5. Performance
6. Visual and interaction quality
7. Code style

## Reference product
- "The reference" is the product we compare with, for capabilities and metric definitions only. `.local/REFERENCE.md`, which is never committed,
  says what it is and where its source lies. That source is read-only.
- Never copy its code, API shapes, names or mistakes. Anything substantial that is adapted goes into `THIRD-PARTY-NOTICES.md`.
- Never use its name, logo, icons or copy in the product. Exceptions: the importer and its docs, `docs/`, and the conformance harness.
- The product name, logo, domain and tracker global come from `Branding` configuration. Never hardcode them in UI strings.

## No comments in code
- No `//`, `/* */`, `///`, `@* *@`, `<!-- -->`, `#region`, commented-out code or TODO notes in any source, test, script or project file.
- Names, small methods and types explain the code. Reasoning goes to `docs/adr/` and `docs/modules/<Project>.md`.

## Small files
- `.cs` and our own `.ts`: 500 lines. `.razor`: 250. `.css`: 500. YAML cases: 150. Docs: 300. This file: 100.
- One top-level type per `.cs` file. Methods at most 40 lines. Split by responsibility; partial classes are not a way around a limit.

## Design
- `internal` by default; `public` only for cross-project API. Composition over inheritance. Classes are `sealed`. No static mutable state.
- Dependencies flow one way (`docs/CODING.md` §1). A new project is added to `AllowedDependencies` first.
- Expected failures return typed results. Exceptions are for bugs and I/O faults and are caught only at boundaries.
- Every module uses the folder template in `docs/CODING.md` §3. No magic numbers or strings.
- A new NuGet or npm package gets one line in `docs/dependencies.md`: purpose, version, licence. Permissive licences only.

## Tenant isolation
- Every tenant-owned row has `workspace_id`. Tenant data is read and written only through `TenantSession`, which sets the row-level security scope.
- Never open a raw connection for tenant data. Never connect the web host as the database owner.
- Every new endpoint, page query, export and tool gets a cross-tenant read and write test.

## Analytics
- SQL is hand-written and parameterised. Only closed sets of column names chosen in code may be interpolated, never input.
- Every metric has one definition, in `docs/metrics.md`. Changing one needs an ADR, a test and a conformance run.
- Never adjust a comparison to make it pass. Intended differences go to `docs/DEVIATIONS.md` with a reason and a pinning test, marked **proposed**.

## Privacy
- No cookies on visitors. Raw IP addresses are never stored or logged. Visitor data never reaches logs, traces or error pages.

## Modern C# (`.editorconfig` violations fail the build)
- Always `var`. File-scoped namespaces, primary constructors, collection expressions, records, `required`, switch expressions, patterns.
- `TimeProvider`, never `DateTime.Now`. `[LoggerMessage]` logging. `[GeneratedRegex]`. `System.Text.Json`. xUnit v3.
- Never block on async (`.Result`, `.Wait()`, `GetAwaiter().GetResult()`, `Thread.Sleep`).
- Private fields are `_camelCase`. Braces always.

## Hot path: the collector (`Visibeam.Collector`, `Visibeam.Ingestion`)
- No LINQ, capturing lambdas, reflection or exceptions for control flow per event. Source-generated JSON only. Trimming-safe.
- No database round trip per event. Precompute lookups (`FrozenDictionary`, `SearchValues`). Measure before and after a change.
- Everything else is cold path: plain, readable C#, without low-level tricks.

## Interface
- Build only with `Visibeam.Components` and the tokens in `docs/design/`. A new component appears in the `/design` gallery.
- Every page has loading, empty, error, partial and no-permission states, both themes, 390 to 2560 px, keyboard use and WCAG 2.2 AA.
- Filters, date range and view live in the URL. No placeholder pages, dead buttons, invented numbers or "coming soon".
- All text comes from resource files, in English and Georgian. Sentence case, short and specific.

## Definition of done
1. Behaviour understood from the reference source and its tests; the parity row in `docs/parity/` is updated.
2. Unit tests, integration tests on real PostgreSQL, and conformance cases for every shared metric.
3. Cross-tenant tests for every new way to reach data.
4. Pages used in a real browser with demo data in both themes, with a clean console.
5. Module doc, ADR and plan updated. `scripts/check.sh` passes; report its actual output.

Never weaken, skip or delete an assertion to make something pass.

## Git
- Commits and branches read as written by a human engineer. Never mention AI, assistants or agents. No attribution lines.
- Nothing that reaches GitHub names the reference product: no file, commit, branch, tag or pull request. `.githooks/pre-push` checks this.
- Small commits in the imperative. Branches: `m2/funnels`, `fix/visit-boundary`.
- Push finished, checked work to the private `origin`. Commit with the repository's configured identity. Never make it public.

## Commands
- Everything: `scripts/check.sh`. Faster, without Docker: `scripts/check.sh --quick`
- Run locally: `scripts/dev.sh` (hosts on this machine) or `docker compose up`
- Conformance: `dotnet test --project tests/Visibeam.Conformance -c Release`; limit with `CONFORMANCE_CASES=overview/`
