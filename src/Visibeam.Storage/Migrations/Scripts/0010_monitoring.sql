create table vitals (
    id uuid not null,
    workspace_id uuid not null,
    site_id uuid not null,
    session_id uuid not null,
    visit_id uuid not null,
    occurred_at timestamptz not null,
    lcp double precision,
    inp double precision,
    cls double precision,
    fcp double precision,
    ttfb double precision,
    tag text,
    path text not null,
    query text,
    title text,
    hostname text,
    referrer_domain text,
    utm_source text,
    utm_medium text,
    utm_campaign text,
    utm_content text,
    utm_term text,
    browser text,
    operating_system text,
    device text,
    screen text,
    language text,
    country text,
    region text,
    city text,
    primary key (site_id, occurred_at, id)
) partition by range (occurred_at);

create table error_issues (
    id uuid not null,
    workspace_id uuid not null,
    site_id uuid not null,
    name text not null,
    message text not null,
    status smallint not null default 1,
    status_changed_at timestamptz,
    reopened_at timestamptz,
    first_seen_at timestamptz not null,
    last_seen_at timestamptz not null,
    primary key (site_id, id)
);

create table error_occurrences (
    id uuid not null,
    workspace_id uuid not null,
    site_id uuid not null,
    session_id uuid not null,
    visit_id uuid not null,
    occurred_at timestamptz not null,
    issue_id uuid not null,
    name text not null,
    message text not null,
    stack text,
    frames jsonb not null,
    tags jsonb not null,
    is_handled boolean not null,
    release text,
    environment text,
    tag text,
    path text not null,
    query text,
    title text,
    hostname text,
    referrer_domain text,
    utm_source text,
    utm_medium text,
    utm_campaign text,
    utm_content text,
    utm_term text,
    browser text,
    operating_system text,
    device text,
    screen text,
    language text,
    country text,
    region text,
    city text,
    primary key (site_id, occurred_at, id)
) partition by range (occurred_at);

create index error_occurrences_issue on error_occurrences (site_id, issue_id, occurred_at);

create function ensure_monitoring_partitions(month date) returns void
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
    first_day date := date_trunc('month', month)::date;
    next_month date := (date_trunc('month', month) + interval '1 month')::date;
    parent text;
begin
    if first_day < date '2000-01-01' or first_day > (now() + interval '2 months')::date then
        raise exception 'month % is outside the supported range', month using errcode = '22008';
    end if;

    perform pg_advisory_xact_lock(hashtext('ensure_monitoring_partitions'));
    foreach parent in array array['vitals', 'error_occurrences'] loop
        execute format(
            'create table if not exists %I partition of %I for values from (%L) to (%L)',
            parent || '_' || to_char(first_day, 'YYYY_MM'),
            parent,
            first_day::timestamp at time zone 'UTC',
            next_month::timestamp at time zone 'UTC');
    end loop;
end
$$;

revoke all on function ensure_monitoring_partitions(date) from public;
grant execute on function ensure_monitoring_partitions(date) to visibeam_collector;

do $$
declare
    tenant_table text;
begin
    foreach tenant_table in array array['vitals', 'error_issues', 'error_occurrences'] loop
        execute format('alter table %I enable row level security', tenant_table);
        execute format('alter table %I force row level security', tenant_table);
        execute format(
            'create policy workspace_boundary on %I to visibeam_web
             using (workspace_id = (select current_workspace()))
             with check (workspace_id = (select current_workspace()))',
            tenant_table);
        execute format('create policy collector_writes on %I to visibeam_collector using (true) with check (true)', tenant_table);
    end loop;
end
$$;

grant select, delete on vitals, error_issues, error_occurrences to visibeam_web;
grant update (status, status_changed_at, reopened_at, first_seen_at) on error_issues to visibeam_web;
grant select, insert on vitals, error_occurrences to visibeam_collector;
grant select, insert, update on error_issues to visibeam_collector;
