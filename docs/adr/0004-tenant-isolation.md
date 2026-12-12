# ADR-0004: Tenant isolation

Status: accepted (M0).

A **workspace** is the tenant. Every tenant-owned row carries `workspace_id`, and PostgreSQL enforces the boundary.

## Enforcement

1. Every tenant table has row-level security enabled **and forced**, with one policy for the web role:
   `workspace_id = current_workspace()` for reading and writing. The function reads `app.workspace_id` and turns an empty value into null,
   so no setting means no rows.
2. Three database roles. `visibeam_owner` owns the schema and runs migrations only. `visibeam_web` serves people and has no bypass.
   `visibeam_collector` has its own explicit policies on the ingestion tables only, for any workspace, because one batch holds events of many.
   Its boundary is the site directory: the workspace of an event is looked up from the site and never taken from the payload. It has no
   access to accounts, shares or reports, and neither role has `BYPASSRLS`.
3. `TenantSession` is the only way to tenant data. It opens a transaction, calls `set_config('app.workspace_id', …, true)`, and hands
   out commands and an EF context on that transaction. The setting ends with the transaction, so a pooled connection carries nothing over.
4. A `TenantSession` is created from a `WorkspaceAccess`, which only the membership check, a share token or an API key can produce.
   A page cannot invent one from an id in the URL.

A forgotten `where` clause therefore returns nothing from another workspace. Queries still filter by site for speed.

## Data outside a workspace

`people` and `sign_in_sessions` exist before a workspace is chosen. They are not tenant data and are reached only through the account
services. `memberships` is readable by workspace or by `app.person_id`, so a person can list their own workspaces.

Share links, API keys, join codes and custom domains also have to be found before a workspace is known. Each gets one `security definer`
function that takes the secret or name and returns only the ids needed to open a `TenantSession`. Background jobs and the administration
area walk the workspaces and open one `TenantSession` each; there is no role that sees all tenants at once.

Partitions are created by `ensure_event_partitions(month)`, a `security definer` function. The roles have rights on the parent tables
only, never on a partition, so a partition cannot be queried around the policy.

## Proof

- An integration test lists every table from the catalogue and fails if one with `workspace_id` lacks forced security, or one without it
  is not on a short, explained list.
- Cross-tenant tests try to read and write through every query, endpoint and, later, share link, export, key and tool.

## Rejected

- EF global query filters alone: one `FromSql` or one raw query forgets them.
- A schema or database per workspace: migrations and connection pools grow with the number of customers.
