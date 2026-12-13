create table saved_reports (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    site_id uuid not null references sites (id) on delete cascade,
    kind smallint not null,
    name text not null,
    definition jsonb not null,
    created_at timestamptz not null,
    updated_at timestamptz not null
);

create index saved_reports_site on saved_reports (site_id, kind, name);

alter table saved_reports enable row level security;
alter table saved_reports force row level security;

create policy workspace_boundary on saved_reports to visibeam_web
    using (workspace_id = (select current_workspace()))
    with check (workspace_id = (select current_workspace()));

grant select, insert, update, delete on saved_reports to visibeam_web;
