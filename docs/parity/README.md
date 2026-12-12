# Feature inventory

One row per capability of the reference, version 3.5.1, with where it lives in the reference source, the Visibeam milestone and a status.
Paths are relative to the `src` folder of its source unless they start with another folder.

| Area | File | Rows |
|---|---|---|
| Collection | [collection.md](collection.md) | C1 to C30 |
| Site analytics | [site-analytics.md](site-analytics.md) | S1 to S29 |
| Behaviour and conversion | [behaviour.md](behaviour.md) | B1 to B23 |
| Growth | [growth.md](growth.md) | G1 to G16 |
| Audience and filters | [audience.md](audience.md) | A1 to A13 |
| Monitoring | [monitoring.md](monitoring.md) | M1 to M12 |
| Workspace | [workspace.md](workspace.md) | W1 to W20 |
| Accounts and administration | [accounts.md](accounts.md) | U1 to U24 |
| Platform | [platform.md](platform.md) | P1 to P22 |

Completeness maps, checked by `scripts/check-docs.sh` against the reference source:
[pages.md](pages.md) (every page) and [endpoints.md](endpoints.md) (every route handler). Settings of the reference are mapped in [configuration.md](configuration.md).

**Status** is one of `planned`, `partial`, `done`, `deferred` (with the reason in the row) and `dropped` (with the reason).
A row is `done` only when the definition of done in `CLAUDE.md` is met.

**Deferred for version 1:** ClickHouse, Kafka, Redis and read replicas (P15 to P17), because storage and ingestion sit behind
interfaces. **Built against a fake provider:** Google Ads and Search Console (G15, G16), because the reference has only their UI.
