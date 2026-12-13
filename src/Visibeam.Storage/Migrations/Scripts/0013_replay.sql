create table site_recorders (
    site_id uuid primary key references sites (id) on delete cascade,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    replay boolean not null,
    heatmap boolean not null,
    replay_rate smallint not null check (replay_rate between 1 and 100),
    heatmap_rate smallint not null check (heatmap_rate between 1 and 100),
    masking smallint not null,
    longest_seconds integer not null check (longest_seconds between 30 and 3600),
    left_out text not null,
    keep_days smallint not null check (keep_days between 1 and 365),
    changed_at timestamptz not null
);

create table recordings (
    site_id uuid not null,
    visit_id uuid not null,
    workspace_id uuid not null,
    session_id uuid not null,
    started_at timestamptz not null,
    ended_at timestamptz not null,
    chunks integer not null,
    moments integer not null,
    bytes bigint not null,
    name text,
    saved_at timestamptz,
    primary key (site_id, visit_id)
);

create index recordings_started on recordings (site_id, started_at);
create index recordings_session on recordings (site_id, session_id);

create table recording_chunks (
    site_id uuid not null,
    visit_id uuid not null,
    page_id uuid not null,
    number integer not null,
    workspace_id uuid not null,
    started_at timestamptz not null,
    content bytea not null,
    primary key (site_id, visit_id, page_id, number),
    foreign key (site_id, visit_id) references recordings (site_id, visit_id) on delete cascade
);

alter table recording_chunks alter column content set storage external;

create table recording_usage (
    site_id uuid not null,
    day date not null,
    workspace_id uuid not null,
    bytes bigint not null,
    primary key (site_id, day)
);

create table page_interactions (
    site_id uuid not null,
    page_id uuid not null,
    number smallint not null,
    workspace_id uuid not null,
    session_id uuid not null,
    visit_id uuid not null,
    occurred_at timestamptz not null,
    kind smallint not null,
    path text not null,
    width_class smallint not null,
    page_width integer not null,
    page_height integer not null,
    x integer,
    y integer,
    depth smallint,
    element text,
    primary key (site_id, page_id, number)
);

create index page_interactions_path on page_interactions (site_id, kind, path, occurred_at);
create index page_interactions_moment on page_interactions (site_id, occurred_at);

create table page_snapshots (
    site_id uuid not null,
    path text not null,
    width_class smallint not null,
    workspace_id uuid not null,
    session_id uuid not null,
    taken_at timestamptz not null,
    page_width integer not null,
    page_height integer not null,
    content bytea not null,
    primary key (site_id, path, width_class)
);

alter table page_snapshots alter column content set storage external;

do $$
declare
    tenant_table text;
begin
    foreach tenant_table in array array[
        'site_recorders', 'recordings', 'recording_chunks', 'recording_usage', 'page_interactions', 'page_snapshots'
    ] loop
        execute format('alter table %I enable row level security', tenant_table);
        execute format('alter table %I force row level security', tenant_table);
        execute format(
            'create policy workspace_boundary on %I to visibeam_web
             using (workspace_id = (select current_workspace()))
             with check (workspace_id = (select current_workspace()))',
            tenant_table);
        execute format('create policy collector_writes on %I to visibeam_collector using (true) with check (true)', tenant_table);
        execute format(
            'create policy site_moves on %I to current_user
             using (site_id in (select id from sites where moved_from is not null))
             with check (true)',
            tenant_table);
    end loop;
end
$$;

grant select, insert, update, delete on site_recorders to visibeam_web;
grant select, delete on recordings, recording_chunks, recording_usage, page_interactions, page_snapshots to visibeam_web;
grant update (name, saved_at) on recordings to visibeam_web;
grant select on site_recorders to visibeam_collector;
grant select, insert, update, delete on recordings, recording_usage, page_interactions, page_snapshots to visibeam_collector;
grant select, insert on recording_chunks to visibeam_collector;
