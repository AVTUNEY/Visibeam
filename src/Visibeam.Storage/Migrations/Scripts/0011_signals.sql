create table alert_rules (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    site_id uuid not null references sites (id) on delete cascade,
    metric smallint not null,
    event_name text,
    test smallint not null,
    threshold double precision,
    unit smallint not null,
    time_zone text not null,
    recipients uuid[] not null,
    is_paused boolean not null,
    next_from timestamptz not null,
    due_at timestamptz not null,
    created_at timestamptz not null,
    updated_at timestamptz not null,
    constraint alert_rules_event check ((metric = 3) = (event_name is not null)),
    constraint alert_rules_threshold check ((test = 3) = (threshold is null))
);

create index alert_rules_site on alert_rules (site_id);
create index alert_rules_due on alert_rules (due_at) where not is_paused;

create table alerts (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    site_id uuid not null references sites (id) on delete cascade,
    rule_id uuid not null references alert_rules (id) on delete cascade,
    metric smallint not null,
    event_name text,
    test smallint not null,
    threshold double precision,
    unit smallint not null,
    time_zone text not null,
    window_from timestamptz not null,
    window_until timestamptz not null,
    value double precision not null,
    typical double precision,
    low double precision,
    high double precision,
    fired_at timestamptz not null,
    notified_at timestamptz,
    unique (rule_id, window_from, window_until)
);

create index alerts_site on alerts (site_id, window_from desc);
create index alerts_waiting on alerts (fired_at) where notified_at is null;

create table report_schedules (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    site_id uuid not null references sites (id) on delete cascade,
    rhythm smallint not null,
    hour smallint not null check (hour between 0 and 23),
    time_zone text not null,
    recipients uuid[] not null,
    is_paused boolean not null,
    due_at timestamptz not null,
    created_at timestamptz not null,
    updated_at timestamptz not null
);

create index report_schedules_site on report_schedules (site_id);
create index report_schedules_due on report_schedules (due_at) where not is_paused;

create table report_deliveries (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    site_id uuid not null references sites (id) on delete cascade,
    schedule_id uuid not null references report_schedules (id) on delete cascade,
    period_from timestamptz not null,
    period_until timestamptz not null,
    is_scheduled boolean not null,
    recipients integer not null,
    sent_at timestamptz not null
);

create unique index report_deliveries_once on report_deliveries (schedule_id, period_from, period_until) where is_scheduled;
create index report_deliveries_site on report_deliveries (site_id, sent_at desc);

do $$
declare
    tenant_table text;
begin
    foreach tenant_table in array array['alert_rules', 'alerts', 'report_schedules', 'report_deliveries'] loop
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

create policy watching on alert_rules for select to current_user using (not is_paused);
create policy watching on alerts for select to current_user using (notified_at is null);
create policy watching on report_schedules for select to current_user using (not is_paused);

create function rules_to_check(moment timestamptz) returns table (workspace_id uuid, id uuid)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select alert_rules.workspace_id, alert_rules.id from alert_rules
    where not alert_rules.is_paused and alert_rules.due_at <= moment
    order by alert_rules.due_at, alert_rules.id
$$;

create function rules_to_notify(since timestamptz) returns table (workspace_id uuid, id uuid)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select distinct alerts.workspace_id, alerts.rule_id from alerts
    where alerts.notified_at is null and alerts.fired_at > since
$$;

create function reports_to_send(moment timestamptz) returns table (workspace_id uuid, id uuid)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select report_schedules.workspace_id, report_schedules.id from report_schedules
    where not report_schedules.is_paused and report_schedules.due_at <= moment
    order by report_schedules.due_at, report_schedules.id
$$;

revoke all on function rules_to_check(timestamptz), rules_to_notify(timestamptz), reports_to_send(timestamptz) from public;
grant execute on function rules_to_check(timestamptz), rules_to_notify(timestamptz), reports_to_send(timestamptz) to visibeam_web;

alter table installation
    add column signing_key bytea not null default sha256(convert_to(gen_random_uuid()::text || gen_random_uuid()::text, 'UTF8'));
