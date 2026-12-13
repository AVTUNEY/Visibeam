# Visibeam.Storage

**Purpose.** PostgreSQL: schema, migrations, tenant boundary, accounts, and the event writer.

**Depends on.** `Visibeam.Domain`, `Visibeam.Ingestion`.

| Folder | Holds |
|---|---|
| `Migrations` | Numbered SQL scripts, applied once in order under an advisory lock; creation of the two service roles |
| `Tenancy` | `WorkspaceAccess`, `TenantSessions`, `TenantSession`: the only way to tenant data (ADR-0004) |
| `Accounts` | First-run set-up, sign-in, profile, password, sessions, one-time password links, workspaces of a person |
| `SecondFactors`, `Keys`, `Providers`, `Protection` | Codes and backup codes, API keys, single sign-on, and the key ring (ADR-0016) |
| `Workspaces` | Creating, renaming and deleting workspaces, members, invitations (ADR-0012) |
| `Administration` | What installation administrators do. Every method checks the administrator in the database |
| `Auditing` | The audit log. `session.Record(...)` writes an entry in the transaction of the action |
| `Moving` | Moves a site with its data to another workspace in pieces |
| `Sites`, `Audiences`, `SavedReports`, `Annotations` | Services for sites, links and pixels (`TrackedAddressService`, ADR-0009; the trigger `reserve_slug` keeps earlier addresses), segments and cohorts, goals and funnels, and chart notes. They check the role, not only the page |
| `Events` | `PostgresEventStore`: receipts, sessions, visits, events, properties, revenue, web vitals and errors in one transaction (ADR-0002, 0003) |
| `Boards` | Boards and personal dashboards (ADR-0015). Checks parts, roles, and that every site and goal belongs to the workspace |
| `Monitoring` | Status of an issue |
| `Recording` | Settings of the recorder, recordings, clicks, pictures of pages, and their expiry (ADR-0014). `RecordingService` saves and deletes a recording |
| `Signals` | Alert rules, alerts, scheduled reports, their recipients, and unsubscribe links. `SignalDirectory` finds work of all workspaces through functions that return ids only |
| `Erasing` | Removes the data of a reset or deleted site in small pieces (ADR-0008), and data older than a site keeps (`DataTrim`, ADR-0017) |
| `Plans` | Plans, usage, limits (`PlanLimits`, asked by the services that add something), billing state, notices (ADR-0017) |
| `Branding` | Settings of logo, colour and domain; `WorkspaceBrands` for everybody who shows them |
| `Visitors` | Finds, exports and erases everything of one distinct id |
| `Shares` | `ShareDirectory` finds a share and checks its password, `ShareService` manages shares, `SharedView` is what an access of a share may see (ADR-0013) |
| `Configuration` | EF Core entities. The schema comes from the SQL scripts, never from the model |

**Invariants.** An applied script is never edited; add a new one. A new tenant table gets a policy and grants in the same script, or
`IsolationTests` fails. Sessions are locked in id order before visits are assigned.

A person's `WorkspaceAccess` is checked by the database whenever a session opens; one that no longer holds sees and changes nothing (ADR-0012).

Shares read through the role `visibeam_share`: a new table is closed to them until a script grants it and adds the policy `share_boundary`.

**Log events.** 2001 to 2099 migrations, 2101 to 2199 accounts, 2201 to 2299 erasing, 2301 to 2399 moving, 2401 to 2499 recordings.
