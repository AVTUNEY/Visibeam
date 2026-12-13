# Visibeam.Storage

**Purpose.** PostgreSQL: schema, migrations, tenant boundary, accounts, and the event writer.

**Depends on.** `Visibeam.Domain`, `Visibeam.Ingestion`.

| Folder | Holds |
|---|---|
| `Migrations` | Numbered SQL scripts, applied once in order under an advisory lock; creation of the two service roles |
| `Tenancy` | `WorkspaceAccess`, `TenantSessions`, `TenantSession`: the only way to tenant data (ADR-0004) |
| `Accounts` | First-run set-up, sign-in, workspaces of a person |
| `Sites`, `Audiences`, `SavedReports`, `Annotations` | Services for sites, links and pixels (`TrackedAddressService`, ADR-0009), segments and cohorts, goals and funnels, and chart notes. They check the role, not only the page |
| `Events` | `PostgresEventStore`: receipts, sessions, visits, events, properties, revenue, web vitals and errors in one transaction (ADR-0002, 0003) |
| `Monitoring` | Status of an issue |
| `Signals` | Alert rules, alerts, scheduled reports, their recipients, and unsubscribe links. `SignalDirectory` finds work of all workspaces through functions that return ids only |
| `Erasing` | Removes the data of a reset or deleted site in small pieces (ADR-0008) |
| `Configuration` | EF Core entities. The schema comes from the SQL scripts, never from the model |

**Invariants.** An applied script is never edited; add a new one. A new tenant table gets a policy and grants in the same script, or
`IsolationTests` fails. Sessions are locked in id order before visits are assigned.

**Log events.** 2001 to 2099 migrations, 2101 to 2199 accounts, 2201 to 2299 erasing.
