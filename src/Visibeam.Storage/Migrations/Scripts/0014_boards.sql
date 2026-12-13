create table boards (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    person_id uuid references people (id) on delete cascade,
    name text not null,
    description text not null,
    layout jsonb not null,
    created_at timestamptz not null,
    updated_at timestamptz not null
);

create index boards_workspace on boards (workspace_id, name) where person_id is null;
create unique index boards_dashboard on boards (workspace_id, person_id) where person_id is not null;

create function current_viewer() returns uuid
language sql stable parallel safe
as $$ select nullif(current_setting('app.viewer_id', true), '')::uuid $$;

alter table boards enable row level security;
alter table boards force row level security;

create policy workspace_boundary on boards to visibeam_web
    using (workspace_id = (select current_workspace()) and (person_id is null or person_id = (select current_viewer())))
    with check (workspace_id = (select current_workspace()) and (person_id is null or person_id = (select current_viewer())));

grant select, insert, update, delete on boards to visibeam_web;
