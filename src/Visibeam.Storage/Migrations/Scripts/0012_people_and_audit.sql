alter table installation
    add column password_sign_in boolean not null default true,
    add column workspace_creation smallint not null default 1;

alter table people
    add column role smallint not null default 2,
    add column first_day_of_week smallint,
    add column standard_range text,
    add column disabled_at timestamptz;

alter table people no force row level security;
update people set role = 3 where id = (select id from people order by created_at, id limit 1);
alter table people force row level security;

create policy administration_reads on people for select to current_user using (role = 3);

alter table sign_in_sessions add column browser text;

alter table workspaces add column deleted_at timestamptz;

create policy administration_reads on workspaces for select to current_user using (true);

alter table sites
    add column moved_from uuid,
    add column moved_at timestamptz;

create index sites_moving on sites (id) where moved_from is not null;

create policy site_moves on sites to current_user
    using (moved_from is not null or workspace_id = (select current_workspace()))
    with check (true);

create table password_links (
    id uuid primary key,
    person_id uuid not null references people (id) on delete cascade,
    token_hash bytea not null unique,
    created_at timestamptz not null,
    expires_at timestamptz not null
);

create index password_links_person on password_links (person_id);

alter table password_links enable row level security;
alter table password_links force row level security;

create policy account_services on password_links to visibeam_web
    using ((select current_workspace()) is null)
    with check ((select current_workspace()) is null);

grant select, insert, delete on password_links to visibeam_web;

create table invitations (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    code_hash bytea not null unique,
    role smallint not null check (role between 1 and 3),
    created_by uuid not null references people (id) on delete cascade,
    created_at timestamptz not null,
    expires_at timestamptz
);

create index invitations_workspace on invitations (workspace_id, created_at);

alter table invitations enable row level security;
alter table invitations force row level security;

create policy workspace_boundary on invitations to visibeam_web
    using (workspace_id = (select current_workspace()))
    with check (workspace_id = (select current_workspace()));

create policy invitation_lookup on invitations for select to current_user using (true);

grant select, insert, delete on invitations to visibeam_web;

create table audit_entries (
    id uuid primary key,
    workspace_id uuid references workspaces (id) on delete cascade,
    occurred_at timestamptz not null,
    action smallint not null,
    person_id uuid,
    person_name text,
    subject text,
    earlier text,
    later text
);

create index audit_entries_time on audit_entries (workspace_id, occurred_at desc, id desc);

alter table audit_entries enable row level security;
alter table audit_entries force row level security;

create policy audit_boundary on audit_entries to visibeam_web
    using (workspace_id is not distinct from (select current_workspace()))
    with check (workspace_id is not distinct from (select current_workspace()));

grant select, insert on audit_entries to visibeam_web;

create function open_workspace(workspace uuid, person uuid, claimed smallint) returns boolean
language plpgsql
set search_path = public, pg_temp
as $$
declare
    nowhere constant uuid := '00000000-0000-0000-0000-000000000000';
    held smallint;
begin
    perform set_config('app.workspace_id', '', true);
    perform set_config('app.person_id', person::text, true);
    select case when people.role = 1 then 1 else memberships.role end into held
    from memberships join people on people.id = memberships.person_id
    where memberships.workspace_id = workspace and memberships.person_id = person and people.disabled_at is null;
    perform set_config('app.person_id', '', true);
    perform set_config('app.workspace_id', (case when held >= claimed then workspace else nowhere end)::text, true);
    return coalesce(held >= claimed, false);
end
$$;

create function find_invitation(hash bytea) returns uuid
language sql stable
security definer
set search_path = public, pg_temp
as $$ select invitations.workspace_id from invitations where invitations.code_hash = hash $$;

create function administered_workspaces(person uuid) returns setof uuid
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select workspaces.id from workspaces
    where workspaces.deleted_at is null
        and exists (select from people where people.id = person and people.role = 3 and people.disabled_at is null)
    order by workspaces.id
$$;

create function workspaces_to_remove() returns setof uuid
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select workspaces.id from workspaces
    where workspaces.deleted_at is not null and not exists (select from sites where sites.moved_from = workspaces.id)
    order by workspaces.id
$$;

create or replace function sites_to_erase() returns table (workspace_id uuid, site_id uuid)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select sites.workspace_id, sites.id from sites
    where (sites.reset_requested_at is not null or sites.deleted_at is not null) and sites.moved_from is null
    order by sites.id
$$;

create function sites_to_move() returns table (workspace_id uuid, site_id uuid)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select sites.workspace_id, sites.id from sites where sites.moved_from is not null order by sites.id
$$;

create function site_tables() returns table (name text, is_configuration boolean)
language sql stable
set search_path = public, pg_temp
as $$
    select pg_class.relname::text,
        exists (
            select from pg_constraint
            where pg_constraint.conrelid = pg_class.oid and pg_constraint.contype = 'f'
                and pg_constraint.confrelid in ('sites'::regclass, 'workspaces'::regclass))
    from pg_class
    where pg_class.relnamespace = 'public'::regnamespace and pg_class.relkind in ('r', 'p') and not pg_class.relispartition
        and (
            select count(*) from pg_attribute
            where pg_attribute.attrelid = pg_class.oid and not pg_attribute.attisdropped
                and pg_attribute.attname in ('site_id', 'workspace_id')) = 2
    order by pg_class.relname
$$;

do $$
declare
    tenant_table text;
begin
    for tenant_table in select name from site_tables() loop
        execute format(
            'create policy site_moves on %I to current_user
             using (site_id in (select id from sites where moved_from is not null))
             with check (true)',
            tenant_table);
    end loop;
end
$$;

create function begin_site_move(moving uuid, receiver uuid, moment timestamptz) returns boolean
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
    source uuid := current_workspace();
    configuration text;
begin
    if source is null or source = receiver then
        return false;
    end if;

    update sites set workspace_id = receiver, moved_from = source, moved_at = moment
    where id = moving and workspace_id = source and deleted_at is null and reset_requested_at is null and moved_from is null;
    if not found then
        return false;
    end if;

    for configuration in select name from site_tables() where is_configuration loop
        execute format('update %I set workspace_id = $1 where site_id = $2 and workspace_id = $3', configuration)
        using receiver, moving, source;
    end loop;
    return true;
end
$$;

create function move_visitors(moving uuid, source uuid, receiver uuid, after text, most integer) returns text
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
    first uuid := coalesce(after, '00000000-0000-0000-0000-000000000000')::uuid;
    last uuid;
begin
    select id into last from sessions where site_id = moving and id > first order by id offset most - 1 limit 1;
    perform 1 from sessions where site_id = moving and id > first and (last is null or id <= last) order by id for update;
    update visits set workspace_id = receiver
    where site_id = moving and session_id > first and (last is null or session_id <= last) and workspace_id = source;
    update session_properties set workspace_id = receiver
    where site_id = moving and session_id > first and (last is null or session_id <= last) and workspace_id = source;
    update sessions set workspace_id = receiver
    where site_id = moving and id > first and (last is null or id <= last) and workspace_id = source;
    return last::text;
end
$$;

create function move_ordered(moving uuid, source uuid, receiver uuid, part text, ordered_by text, after text, most integer) returns text
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
    last text;
    beyond text := case when after is null then '' else format('and %I > %L', ordered_by, after) end;
begin
    execute format('select %I::text from %I where site_id = $1 %s order by %I offset $2 limit 1', ordered_by, part, beyond, ordered_by)
    into last using moving, most - 1;
    execute format(
        'update %I set workspace_id = $1 where site_id = $2 and workspace_id = $3 %s %s',
        part, beyond, case when last is null then '' else format('and %I <= %L', ordered_by, last) end)
    using receiver, moving, source;
    return last;
end
$$;

create function move_rest(moving uuid, source uuid, receiver uuid, part text, most integer) returns text
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
    moved integer;
begin
    execute format(
        'update %I set workspace_id = $1 where ctid = any (array(select ctid from %I where site_id = $2 and workspace_id = $3 limit $4 for update))',
        part, part)
    using receiver, moving, source, most;
    get diagnostics moved = row_count;
    return case when moved = most then 'more' end;
end
$$;

create function move_site_piece(moving uuid, part text, after text, most integer) returns text
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
    source uuid;
    receiver uuid;
begin
    select moved_from, workspace_id into source, receiver from sites
    where id = moving and moved_from is not null and workspace_id = current_workspace()
    for no key update;
    if not found or not exists (select from site_tables() where name = part and not is_configuration) then
        return null;
    end if;

    return case
        when part in ('visits', 'session_properties') then null
        when part = 'sessions' then move_visitors(moving, source, receiver, after, most)
        when part = 'event_receipts' then move_ordered(moving, source, receiver, part, 'event_id', after, most)
        when exists (select from pg_class where oid = part::regclass and relkind = 'p')
            then move_ordered(moving, source, receiver, part, 'occurred_at', after, most)
        else move_rest(moving, source, receiver, part, most)
    end;
end
$$;

revoke all on function
    find_invitation(bytea), administered_workspaces(uuid), workspaces_to_remove(), sites_to_move(), begin_site_move(uuid, uuid, timestamptz),
    move_visitors(uuid, uuid, uuid, text, integer), move_ordered(uuid, uuid, uuid, text, text, text, integer),
    move_rest(uuid, uuid, uuid, text, integer), move_site_piece(uuid, text, text, integer) from public;

grant execute on function
    find_invitation(bytea), administered_workspaces(uuid), workspaces_to_remove(), sites_to_move(), begin_site_move(uuid, uuid, timestamptz),
    move_site_piece(uuid, text, text, integer) to visibeam_web;
