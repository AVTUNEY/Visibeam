# Platform

API, clients, languages, configuration and deployment.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| P1 | REST API for everything in the dashboard | `app/api/**` | M7 | planned |
| P2 | OpenAPI document | `openapi/` | M7 | planned |
| P3 | Generated clients. Ours: .NET and TypeScript | `packages/api-client` | M7 | planned |
| P4 | Older report endpoints kept for old clients. Dropped: we have no old clients | `(compat)/compat/api` | none | dropped |
| P5 | MCP server over HTTP with read-only tools and API keys | `app/mcp`, `lib/mcp`, `packages/mcp` | M7 | planned |
| P6 | Interface languages: 54 in the reference; ours English and Georgian, others by adding a resource file | `public/intl/messages` | M1 (structure), M8 (complete) | planned |
| P7 | Country, region and language names in the interface language | `public/intl/country`, `public/iso-3166-2.json` | M1 (countries), M8 (all) | planned |
| P8 | Numbers, dates and currencies by locale | `lib/format.ts`, `lib/lang.ts` | M1 | planned |
| P9 | Configuration by environment variables | `process.env.*`, mapped one by one in [configuration.md](configuration.md) | M1 to M8 | planned |
| P10 | Renamed tracker script and collection path, against ad blockers | `TRACKER_SCRIPT_NAME`, `COLLECT_API_ENDPOINT` | M1 | planned |
| P11 | Running under a sub-path | `BASE_PATH` | M8 | planned |
| P12 | Container image and compose file | `Dockerfile`, `docker-compose.yml` | M1 (local), M8 (production) | planned |
| P13 | Health endpoint | `api/heartbeat` | M1 | planned |
| P14 | Database migrations on start, can be switched off | `scripts/check-db.js`, `SKIP_DB_MIGRATION` | M1 | planned |
| P15 | ClickHouse event storage. Deferred: `IEventStore` and the report queries are the seam | `lib/clickhouse.ts` | after v1 | deferred |
| P16 | Kafka ingestion. Deferred: `IEventStore` is the seam | `lib/kafka.ts` | after v1 | deferred |
| P17 | Redis cache and read replicas. Deferred: not needed at the target load | `lib/redis.ts`, `DATABASE_REPLICA_URL` | after v1 | deferred |
| P18 | Geolocation database: path, download with a licence key | `scripts/build-geo.js`, `GEOLITE_DB_PATH` | M1 (path), M8 (download) | planned |
| P19 | Usage telemetry and update checks to the vendor. Dropped: a privacy product does not call home | `api/scripts/telemetry`, `store/version.ts` | none | dropped |
| P20 | Feature flags for the vendor's hosting. Dropped: specific to that host | `lib/flags.ts`, `.well-known/vercel/flags` | none | dropped |
| P21 | Security headers and cross-origin rules | `lib/csp.ts`, `lib/cors.ts`, `next.config.ts` | M1 | planned |
| P22 | Test console that sends sample events, for developers | `(main)/console/[websiteId]` | M1 (`tools/` test page) | planned |
