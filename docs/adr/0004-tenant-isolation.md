# ADR-0004: Tenant isolation

Status: accepted (M0).

A **workspace** is the tenant. Every tenant-owned row carries `workspace_id`, and PostgreSQL enforces the boundary.

## Enforcement

1. Every tenant table has row-level security enabled **and forced**, with one policy:
   `workspace_id = current_setting('app.workspace_id', true)::uuid` for reading and writing. No setting means no rows.
2. Three database roles. `visibeam_owner` owns the schema and runs migrations only. `visibeam_web` serves people and has no bypass.
   `visibeam_collector` can insert events, sessions and visits for any workspace, and read only what the writer needs. It cannot
   read accounts.
3. `TenantSession` is the only way to tenant data. It opens a transaction, calls `set_config('app.workspace_id', …, true)`, and hands
   out commands and an EF context on that transaction. The setting ends with the transaction, so a pooled connection carries nothing over.
4. A `TenantSession` is created from a `WorkspaceAccess`, which only the membership check, a share token or an API key can produce.
   A page cannot invent one from an id in the URL.

A forgotten `where` clause therefore returns nothing from another workspace. Queries still filter by site for speed.

## Data outside a workspace

`people` and `sign_in_sessions` exist before a workspace is chosen. They are not tenant data and are reached only through the account
services. `memberships` is readable by workspace or by `app.person_id`, so a person can list their own workspaces.

## Proof

- An integration test lists every table from the catalogue and fails if one with `workspace_id` lacks forced security, or one without it
  is not on a short, explained list.
- Cross-tenant tests try to read and write through every query, endpoint and, later, share link, export, key and tool.

## Rejected

- EF global query filters alone: one `FromSql` or one raw query forgets them.
- A schema or database per workspace: migrations and connection pools grow with the number of customers.
