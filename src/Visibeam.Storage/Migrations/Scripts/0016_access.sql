alter table installation add column requires_second_factor boolean not null default false;

alter table workspaces add column requires_second_factor boolean not null default false;

alter table people
    add column requires_second_factor boolean not null default false,
    add column has_password boolean not null default true;

create table protection_keys (
    name text primary key,
    content text not null,
    created_at timestamptz not null default now()
);

create table second_factors (
    person_id uuid primary key references people (id) on delete cascade,
    protected_key text not null,
    created_at timestamptz not null,
    confirmed_at timestamptz,
    last_step bigint not null default 0,
    failures integer not null default 0,
    locked_until timestamptz
);

create table backup_codes (
    person_id uuid not null references second_factors (person_id) on delete cascade,
    code_hash bytea not null,
    primary key (person_id, code_hash)
);

create table sign_in_challenges (
    id uuid primary key,
    person_id uuid not null references people (id) on delete cascade,
    token_hash bytea not null unique,
    browser text,
    provider text,
    created_at timestamptz not null,
    expires_at timestamptz not null
);

create index sign_in_challenges_person on sign_in_challenges (person_id);

create table provider_links (
    issuer text not null,
    subject text not null,
    person_id uuid not null references people (id) on delete cascade,
    created_at timestamptz not null,
    primary key (issuer, subject),
    unique (person_id, issuer)
);

create table api_keys (
    id uuid primary key,
    person_id uuid not null references people (id) on delete cascade,
    name text not null,
    key_hash bytea not null unique,
    hint text not null,
    may_change boolean not null,
    created_at timestamptz not null,
    expires_at timestamptz,
    last_used_at timestamptz
);

create index api_keys_person on api_keys (person_id, created_at);

create table api_key_workspaces (
    key_id uuid not null references api_keys (id) on delete cascade,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    primary key (key_id, workspace_id)
);

create index api_key_workspaces_workspace on api_key_workspaces (workspace_id);

do $$
declare
    account_table text;
begin
    foreach account_table in array array['protection_keys', 'second_factors', 'backup_codes', 'sign_in_challenges', 'provider_links', 'api_keys', 'api_key_workspaces'] loop
        execute format('alter table %I enable row level security', account_table);
        execute format('alter table %I force row level security', account_table);
    end loop;

    foreach account_table in array array['protection_keys', 'second_factors', 'backup_codes', 'sign_in_challenges', 'provider_links'] loop
        execute format(
            'create policy account_services on %I to visibeam_web
             using ((select current_workspace()) is null)
             with check ((select current_workspace()) is null)',
            account_table);
    end loop;
end
$$;

create policy own_keys on api_keys to visibeam_web
    using (person_id = (select current_person()) and (select current_workspace()) is null)
    with check (person_id = (select current_person()) and (select current_workspace()) is null);

create policy own_keys on api_key_workspaces to visibeam_web
    using (key_id in (select id from api_keys where person_id = (select current_person())))
    with check (key_id in (select id from api_keys where person_id = (select current_person())));

create policy key_lookup on api_keys to current_user using (true) with check (true);
create policy key_lookup on api_key_workspaces for select to current_user using (true);
create policy key_lookup on memberships for select to current_user using (true);
create policy key_lookup on people for select to current_user using (true);

grant select, insert on protection_keys to visibeam_web;
grant select, insert, update, delete on second_factors to visibeam_web;
grant select, insert, delete on backup_codes, sign_in_challenges, provider_links, api_keys, api_key_workspaces to visibeam_web;

create function find_api_key(hash bytea, moment timestamptz)
returns table (key_id uuid, person_id uuid, workspace_id uuid, role smallint)
language plpgsql
security definer
set search_path = public, pg_temp
as $$
#variable_conflict use_column
begin
    update api_keys set last_used_at = moment
    from people
    where api_keys.key_hash = hash and (api_keys.expires_at is null or api_keys.expires_at > moment)
        and people.id = api_keys.person_id and people.disabled_at is null
        and (api_keys.last_used_at is null or api_keys.last_used_at < moment - interval '1 minute');
    return query
    select api_keys.id, api_keys.person_id, memberships.workspace_id,
        least(
            case when api_keys.may_change then 2 else 1 end,
            case when people.role = 1 then 1 else memberships.role end)::smallint
    from api_keys
        join people on people.id = api_keys.person_id and people.disabled_at is null
        left join (
            api_key_workspaces join memberships on memberships.workspace_id = api_key_workspaces.workspace_id
        ) on api_key_workspaces.key_id = api_keys.id and memberships.person_id = api_keys.person_id
    where api_keys.key_hash = hash and (api_keys.expires_at is null or api_keys.expires_at > moment);
end
$$;

revoke all on function find_api_key(bytea, timestamptz) from public;

grant execute on function find_api_key(bytea, timestamptz) to visibeam_web;
