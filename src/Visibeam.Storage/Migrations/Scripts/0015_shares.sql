create table shares (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    kind smallint not null,
    site_id uuid references sites (id) on delete cascade,
    board_id uuid references boards (id) on delete cascade,
    name text not null,
    slug text not null,
    password_hash text,
    last_day date,
    time_zone text not null,
    range text,
    allows_filters boolean not null,
    shows_notes boolean not null,
    theme text not null,
    sections text[] not null,
    properties text[] not null,
    frame_origins text[] not null,
    is_on boolean not null,
    revision integer not null,
    created_at timestamptz not null,
    updated_at timestamptz not null,
    constraint shares_kind check (
        (kind = 0 and site_id is not null and board_id is null)
        or (kind = 1 and board_id is not null and site_id is null))
);

create unique index shares_slug on shares (slug);
create index shares_site on shares (site_id) where site_id is not null;
create index shares_board on shares (board_id) where board_id is not null;

alter table shares enable row level security;
alter table shares force row level security;

create policy workspace_boundary on shares to visibeam_web
    using (workspace_id = (select current_workspace()))
    with check (workspace_id = (select current_workspace()));

grant select, insert, update, delete on shares to visibeam_web;

create function share_is_open(share shares) returns boolean
language sql stable
as $$
    select share.is_on
        and (share.last_day is null or now() < ((share.last_day + 1)::timestamp at time zone share.time_zone))
        and not exists (select from sites where sites.id = share.site_id and sites.deleted_at is not null)
$$;

create policy share_lookup on shares for select to current_user using (true);
create policy share_lookup on boards for select to current_user using (person_id is null);

create policy site_moves on shares to current_user
    using (site_id in (select id from sites where moved_from is not null))
    with check (true);

create function find_share(wanted text) returns table (workspace_id uuid, share_id uuid)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select shares.workspace_id, shares.id from shares
    where shares.slug = wanted and share_is_open(shares)
$$;

create function sites_of_share(share shares) returns uuid[]
language sql stable
as $$
    select case share.kind
        when 0 then array[share.site_id]
        else array(
            select distinct (part ->> 'siteId')::uuid
            from boards cross join jsonb_array_elements(boards.layout -> 'parts') as part
            where boards.id = share.board_id and boards.workspace_id = share.workspace_id and boards.person_id is null and part ->> 'siteId' is not null)
    end
$$;

create function open_share(wanted uuid, known_revision integer) returns boolean
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
    nowhere constant uuid := '00000000-0000-0000-0000-000000000000';
    found_share shares;
begin
    select shares.* into found_share from shares
    where shares.id = wanted and shares.revision = known_revision and share_is_open(shares);
    perform set_config('app.person_id', '', true);
    perform set_config('app.workspace_id', coalesce(found_share.workspace_id, nowhere)::text, true);
    perform set_config('app.shared_sites', coalesce(sites_of_share(found_share), '{}')::text, true);
    perform set_config('app.shared_board', coalesce(found_share.board_id::text, ''), true);
    perform set_config('app.shared_properties', coalesce(found_share.properties, '{}')::text, true);
    perform set_config('app.shares_notes', coalesce(found_share.shows_notes, false)::text, true);
    return found_share.id is not null;
end
$$;

revoke all on function find_share(text) from public;
grant execute on function find_share(text) to visibeam_web;
revoke all on function open_share(uuid, integer) from public;
grant execute on function open_share(uuid, integer) to visibeam_web;

create function shared_sites() returns uuid[]
language sql stable parallel safe
as $$ select nullif(current_setting('app.shared_sites', true), '')::uuid[] $$;

create function shared_board() returns uuid
language sql stable parallel safe
as $$ select nullif(current_setting('app.shared_board', true), '')::uuid $$;

create function shared_properties() returns text[]
language sql stable parallel safe
as $$ select nullif(current_setting('app.shared_properties', true), '')::text[] $$;

create function shares_notes() returns boolean
language sql stable parallel safe
as $$ select coalesce(nullif(current_setting('app.shares_notes', true), '')::boolean, false) $$;

do $$
declare
    shared_table text;
begin
    foreach shared_table in array array['sessions', 'visits', 'events', 'revenue', 'vitals', 'saved_reports'] loop
        execute format(
            'create policy share_boundary on %I for select to visibeam_share
             using (workspace_id = (select current_workspace()) and site_id = any ((select shared_sites())::uuid[]))',
            shared_table);
    end loop;
end
$$;

create policy share_boundary on sites for select to visibeam_share
    using (workspace_id = (select current_workspace()) and id = any ((select shared_sites())::uuid[]));

create policy share_boundary on boards for select to visibeam_share
    using (workspace_id = (select current_workspace()) and id = (select shared_board()) and person_id is null);

create policy share_boundary on event_properties for select to visibeam_share
    using (
        workspace_id = (select current_workspace())
        and site_id = any ((select shared_sites())::uuid[])
        and key = any ((select shared_properties())::text[]));

create policy share_boundary on annotations for select to visibeam_share
    using (
        workspace_id = (select current_workspace())
        and site_id = any ((select shared_sites())::uuid[])
        and (select shares_notes()));

grant usage on schema public to visibeam_share;
grant select on sites, visits, events, event_properties, revenue, vitals, saved_reports, annotations, boards to visibeam_share;
grant select (
    id, workspace_id, site_id, browser, operating_system, device, screen, language, country, region, city, first_seen_at, last_seen_at
) on sessions to visibeam_share;
