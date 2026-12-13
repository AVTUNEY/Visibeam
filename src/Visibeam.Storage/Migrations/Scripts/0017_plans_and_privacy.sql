create table plans (
    code text primary key,
    position integer not null,
    is_offered boolean not null,
    is_standard boolean not null,
    monthly_events bigint check (monthly_events > 0),
    grace_events bigint not null check (grace_events >= 0),
    sites integer check (sites > 0),
    members integer check (members > 0),
    kept_days integer check (kept_days >= 30),
    features text[] not null,
    past_due_rule smallint not null,
    past_due_days integer not null check (past_due_days >= 0)
);

insert into plans values ('unlimited', 0, true, true, null, 0, null, null, null, array['WhiteLabel'], 0, 0);

create table workspace_billing (
    workspace_id uuid primary key references workspaces (id) on delete cascade,
    plan text not null references plans (code),
    plan_since timestamptz not null,
    state smallint not null,
    past_due_since timestamptz,
    changed_at timestamptz not null,
    constraint workspace_billing_state check ((state = 2) = (past_due_since is not null))
);

create table workspace_brands (
    workspace_id uuid primary key references workspaces (id) on delete cascade,
    version uuid not null unique,
    logo bytea,
    logo_type text,
    accent text check (accent ~ '^#[0-9a-f]{6}$'),
    domain text,
    domain_token text not null,
    domain_verified_at timestamptz,
    uses_domain boolean not null,
    changed_at timestamptz not null,
    constraint workspace_brands_logo check ((logo is null) = (logo_type is null))
);

alter table workspace_brands alter column logo set storage external;
create unique index workspace_brands_domain on workspace_brands (domain) where domain_verified_at is not null;

create table event_usage (
    workspace_id uuid not null,
    day date not null,
    slot smallint not null,
    events bigint not null,
    primary key (workspace_id, day, slot)
);

create table usage_notices (
    workspace_id uuid not null references workspaces (id) on delete cascade,
    month date not null,
    level smallint not null,
    sent_at timestamptz not null,
    primary key (workspace_id, month, level)
);

create table collector_reports (
    id uuid primary key,
    name text not null,
    started_at timestamptz not null,
    reported_at timestamptz not null,
    stored_last_minute bigint not null,
    stored bigint not null,
    spooled bigint not null,
    unavailable bigint not null,
    over_quota bigint not null,
    invalid bigint not null,
    unstorable bigint not null,
    queue_depth integer not null,
    queue_capacity integer not null,
    spool_files integer not null,
    spool_bytes bigint not null,
    spool_limit bigint not null,
    set_aside_files integer not null,
    last_failure_at timestamptz,
    last_replay_at timestamptz,
    last_replay_events bigint not null
);

alter table sites
    add column kept_days integer check (kept_days >= 30),
    add column trimmed_until timestamptz;

do $$
declare
    tenant_table text;
begin
    foreach tenant_table in array array['workspace_billing', 'workspace_brands', 'event_usage', 'usage_notices'] loop
        execute format('alter table %I enable row level security', tenant_table);
        execute format('alter table %I force row level security', tenant_table);
        execute format(
            'create policy workspace_boundary on %I to visibeam_web
             using (workspace_id = (select current_workspace()))
             with check (workspace_id = (select current_workspace()))',
            tenant_table);
        execute format('create policy installation_reads on %I for select to current_user using (true)', tenant_table);
    end loop;
end
$$;

create policy installation_reads on sites for select to current_user using (true);
create policy collector_writes on event_usage to visibeam_collector using (true) with check (true);

grant select, insert, update on plans to visibeam_web;
grant select, insert, update, delete on workspace_billing, workspace_brands to visibeam_web;
grant select, delete on event_usage to visibeam_web;
grant select, insert on usage_notices to visibeam_web;
grant select, insert, update on event_usage to visibeam_collector;
grant select, insert, update, delete on collector_reports to visibeam_collector;
grant select on collector_reports to visibeam_web;

create function plan_of(workspace uuid) returns plans
language sql stable
set search_path = public, pg_temp
as $$
    select plans from plans
    where plans.code = coalesce(
        (select workspace_billing.plan from workspace_billing where workspace_billing.workspace_id = workspace),
        (select standard.code from plans as standard where standard.is_standard limit 1))
$$;

create function workspaces_over_quota(moment timestamptz) returns setof uuid
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select event_usage.workspace_id from event_usage
    where event_usage.day >= date_trunc('month', moment at time zone 'UTC')::date
        and event_usage.day < (date_trunc('month', moment at time zone 'UTC') + interval '1 month')::date
        and exists (select from plans where plans.monthly_events is not null)
    group by event_usage.workspace_id
    having sum(event_usage.events) >= (
        select plan.monthly_events + plan.grace_events from plan_of(event_usage.workspace_id) as plan)
$$;

create function usage_to_notify(moment timestamptz) returns table (workspace_id uuid, level smallint)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    with month as (
        select date_trunc('month', moment at time zone 'UTC')::date as first_day
    ), used as (
        select event_usage.workspace_id as id, sum(event_usage.events) as events from event_usage cross join month
        where event_usage.day >= month.first_day and event_usage.day < (month.first_day + interval '1 month')::date
            and exists (select from plans where plans.monthly_events is not null)
        group by event_usage.workspace_id
    ), reached as (
        select used.id, (case when used.events >= plan.monthly_events then 2 else 1 end)::smallint as level
        from used cross join lateral plan_of(used.id) as plan
        where used.events >= plan.monthly_events * 0.8
    )
    select reached.id, reached.level from reached cross join month
    where not exists (
        select from usage_notices
        where usage_notices.workspace_id = reached.id and usage_notices.month = month.first_day and usage_notices.level >= reached.level)
        and exists (select from workspaces where workspaces.id = reached.id and workspaces.deleted_at is null)
    order by reached.id
$$;

create function data_kept_from(workspace uuid, own_days integer, moment timestamptz) returns timestamptz
language sql stable
set search_path = public, pg_temp
as $$
    select (date_trunc('day', moment at time zone 'UTC') - make_interval(days => least(own_days, (
        select plan.kept_days from plan_of(workspace) as plan
        where not exists (
            select from workspace_billing
            where workspace_billing.workspace_id = workspace and workspace_billing.plan_since > moment - interval '7 days')))))
        at time zone 'UTC'
$$;

create function sites_to_trim(moment timestamptz) returns table (workspace_id uuid, site_id uuid, kept_from timestamptz)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select sites.workspace_id, sites.id, kept.since
    from sites cross join lateral (select data_kept_from(sites.workspace_id, sites.kept_days, moment)) as kept (since)
    where kept.since is not null and (sites.trimmed_until is null or sites.trimmed_until < kept.since)
        and sites.deleted_at is null and sites.reset_requested_at is null and sites.moved_from is null
    order by sites.id
$$;

create function is_month_expired(part regclass, month_end timestamptz, moment timestamptz) returns boolean
language plpgsql
stable
set search_path = public, pg_temp
as $$
declare
    present uuid;
begin
    loop
        execute format('select site_id from %s where $1 is null or site_id > $1 order by site_id limit 1', part) into present using present;
        if present is null then
            return true;
        end if;

        if not exists (
            select from sites where sites.id = present and data_kept_from(sites.workspace_id, sites.kept_days, moment) >= month_end) then
            return false;
        end if;
    end loop;
end
$$;

create function drop_expired_month(moment timestamptz) returns text
language plpgsql
security definer
set search_path = public, pg_temp
set lock_timeout = '300ms'
as $$
declare
    part record;
begin
    if not pg_try_advisory_xact_lock(hashtext('drop_expired_month')) or not exists (
        select from sites where data_kept_from(sites.workspace_id, sites.kept_days, moment) is not null) then
        return null;
    end if;

    for part in
        select child.oid::regclass as name, parent.oid::regclass as parent, child.relname::text as label,
            (to_date(right(child.relname, 7), 'YYYY_MM') + interval '1 month') at time zone 'UTC' as month_end
        from pg_inherits
        join pg_class as child on child.oid = pg_inherits.inhrelid
        join pg_class as parent on parent.oid = pg_inherits.inhparent
        where parent.relkind = 'p' and parent.relnamespace = 'public'::regnamespace and child.relname ~ '_\d{4}_\d{2}$'
        order by 3, 1
    loop
        continue when part.month_end > moment - interval '30 days' or not is_month_expired(part.name, part.month_end, moment);
        begin
            execute format('lock table only %s in access exclusive mode', part.parent);
            if is_month_expired(part.name, part.month_end, moment) then
                execute format('drop table %s', part.name);
                return part.label;
            end if;
        exception when lock_not_available then
            continue;
        end;
    end loop;
    return null;
end
$$;

create function find_brand(wanted uuid) returns uuid
language sql stable
security definer
set search_path = public, pg_temp
as $$ select workspace_brands.workspace_id from workspace_brands where workspace_brands.version = wanted $$;

create function find_domain(wanted text) returns uuid
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select workspace_brands.workspace_id from workspace_brands
    where workspace_brands.domain = wanted and workspace_brands.domain_verified_at is not null
$$;

revoke all on function
    workspaces_over_quota(timestamptz), usage_to_notify(timestamptz), sites_to_trim(timestamptz), drop_expired_month(timestamptz), find_brand(uuid), find_domain(text) from public;

grant execute on function
    usage_to_notify(timestamptz), sites_to_trim(timestamptz), drop_expired_month(timestamptz), find_brand(uuid), find_domain(text) to visibeam_web;
grant execute on function workspaces_over_quota(timestamptz) to visibeam_collector;
