create table audiences (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    site_id uuid not null references sites (id) on delete cascade,
    kind smallint not null,
    name text not null,
    definition jsonb not null,
    created_at timestamptz not null,
    updated_at timestamptz not null
);

create index audiences_site on audiences (site_id, kind, name);

create table annotations (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    site_id uuid not null references sites (id) on delete cascade,
    person_id uuid references people (id) on delete set null,
    occurred_at timestamptz not null,
    is_all_day boolean not null,
    note text not null,
    created_at timestamptz not null,
    updated_at timestamptz not null
);

create index annotations_site on annotations (site_id, occurred_at);

do $$
declare
    tenant_table text;
begin
    foreach tenant_table in array array['audiences', 'annotations'] loop
        execute format('alter table %I enable row level security', tenant_table);
        execute format('alter table %I force row level security', tenant_table);
        execute format(
            'create policy workspace_boundary on %I to visibeam_web
             using (workspace_id = (select current_workspace()))
             with check (workspace_id = (select current_workspace()))',
            tenant_table);
        execute format('grant select, insert, update, delete on %I to visibeam_web', tenant_table);
    end loop;
end
$$;
