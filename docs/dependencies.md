# Dependencies

One line per direct dependency. Licences are those of the exact version. Nothing with a copyleft or paid licence ships in the product.

## NuGet

| Package | Version | Licence | Purpose | Ships |
|---|---|---|---|---|
| Npgsql | 10.0.4 | PostgreSQL | Database driver, `COPY` | yes |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | PostgreSQL | EF Core provider | yes |
| Microsoft.EntityFrameworkCore.Relational | 10.0.16 | MIT | Accounts and configuration storage | yes |
| Microsoft.Extensions.Identity.Core | 10.0.16 | MIT | Password hashing | yes |
| Microsoft.AspNetCore.Authentication.OpenIdConnect | 10.0.16 | MIT | Single sign-on | yes |
| Microsoft.Bcl.Cryptography | 10.0.16 | MIT | Comes with the package above; named because its older default has a known flaw | yes |
| Microsoft.AspNetCore.OpenApi | 10.0.16 | MIT | Document of the API, made from the endpoints | yes |
| ModelContextProtocol.AspNetCore | 2.4.1 | Apache-2.0 | Official SDK of the Model Context Protocol: the server at `/mcp`. It brings `ModelContextProtocol`, `ModelContextProtocol.Core` (both Apache-2.0) and `Microsoft.Extensions.AI.Abstractions` (MIT) | yes |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.16 | MIT | Background services in libraries | yes |
| DnsClient | 1.8.0 | Apache-2.0 | Looks up the TXT record that proves a custom domain; .NET resolves addresses only | yes |
| MaxMind.Db | 5.3.0 | Apache-2.0 | Reading a local geolocation database | yes |
| OpenTelemetry.Extensions.Hosting | 1.21.0 | Apache-2.0 | Metrics and traces | yes |
| OpenTelemetry.Exporter.OpenTelemetryProtocol | 1.21.0 | Apache-2.0 | Export to a collector | yes |
| OpenTelemetry.Instrumentation.AspNetCore | 1.21.0 | Apache-2.0 | Request telemetry | yes |
| Npgsql.OpenTelemetry | 10.0.4 | PostgreSQL | Database traces | yes |
| Microsoft.CodeAnalysis.CSharp | 5.0.0 | MIT | Architecture tests read source with it | no |
| xunit.v3 | 4.0.4 | Apache-2.0 | Tests | no |
| xunit.v3.extensibility.core | 4.0.4 | Apache-2.0 | Shared test fixtures | no |
| Testcontainers.PostgreSql | 4.17.0 | MIT | Real PostgreSQL in tests | no |
| bunit | 2.15.2 | MIT | Component tests | no |
| YamlDotNet | 18.1.1 | MIT | Conformance cases | no |
| Microsoft.Extensions.TimeProvider.Testing | 10.x | MIT | Fake clock | no |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.16 | MIT | Hosts under test | no |

## npm (build and test only, except where noted)

| Package | Version | Licence | Purpose | Ships |
|---|---|---|---|---|
| echarts | 6.1.0 | Apache-2.0 | Charts, bundled and self-hosted | yes |
| @rrweb/record | 2.4.0 | MIT | Records a page for replays and pictures, bundled into the recorder script | yes |
| @rrweb/replay | 2.4.0 | MIT | Plays recordings, bundled into the stage script | yes |
| esbuild | 0.28.2 | MIT | Bundles the tracker and chart module | no |
| typescript | 7.0.2 | Apache-2.0 | Type checking | no |
| @playwright/test | 1.66.0 | Apache-2.0 | Browser tests | no |
| @axe-core/playwright | 4.14.1 | MPL-2.0 | Accessibility checks. Test tool only, never distributed | no |

## Test data

| File | Source | Licence | Purpose | Ships |
|---|---|---|---|---|
| `tests/Visibeam.Conformance/fixtures/GeoIP2-City-Test.mmdb` | `test-data/` of github.com/maxmind/MaxMind-DB at `b01eaf5` | Apache-2.0 or MIT; used under MIT | Places in the conformance cases | no |

## Not used

- BlazorBlueprint.Primitives 4.2.0: evaluated and replaced by platform features (ADR-0007).
- ApexCharts: its licence requires a paid OEM licence inside a redistributed product.
- A user-agent parser package: the regular-expression sets are slow on the ingestion path. We keep a small ordered rule table.
