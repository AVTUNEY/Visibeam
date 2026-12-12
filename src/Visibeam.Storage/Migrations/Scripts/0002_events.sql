create table sessions (
    id uuid not null,
    workspace_id uuid not null,
    site_id uuid not null,
    distinct_id text,
    browser text,
    operating_system text,
    device text,
    screen text,
    language text,
    country text,
    region text,
    city text,
    first_seen_at timestamptz not null,
    last_seen_at timestamptz not null,
    primary key (site_id, id)
);

create index sessions_distinct_id on sessions (site_id, distinct_id) where distinct_id is not null;

create table visits (
    id uuid not null,
    workspace_id uuid not null,
    site_id uuid not null,
    session_id uuid not null,
    started_at timestamptz not null,
    ended_at timestamptz not null,
    views integer not null,
    custom_events integer not null,
    primary key (site_id, id)
);

create index visits_session on visits (site_id, session_id, started_at);
create index visits_started on visits (site_id, started_at);

create table events (
    id uuid not null,
    workspace_id uuid not null,
    site_id uuid not null,
    session_id uuid not null,
    visit_id uuid not null,
    occurred_at timestamptz not null,
    kind smallint not null,
    channel smallint not null,
    name text,
    tag text,
    path text not null,
    query text,
    title text,
    hostname text,
    referrer_domain text,
    referrer_path text,
    referrer_query text,
    utm_source text,
    utm_medium text,
    utm_campaign text,
    utm_content text,
    utm_term text,
    google_click_id text,
    meta_click_id text,
    microsoft_click_id text,
    tiktok_click_id text,
    linkedin_click_id text,
    x_click_id text,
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

create index events_visit on events (site_id, visit_id, occurred_at);
create index events_session on events (site_id, session_id, occurred_at);

create table event_properties (
    event_id uuid not null,
    workspace_id uuid not null,
    site_id uuid not null,
    session_id uuid not null,
    occurred_at timestamptz not null,
    event_name text,
    key text not null,
    kind smallint not null,
    text_value text,
    number_value numeric(19, 4),
    date_value timestamptz,
    position smallint not null,
    primary key (site_id, occurred_at, event_id, position)
) partition by range (occurred_at);

create index event_properties_key on event_properties (site_id, key, occurred_at);

create table revenue (
    event_id uuid not null,
    workspace_id uuid not null,
    site_id uuid not null,
    session_id uuid not null,
    occurred_at timestamptz not null,
    event_name text,
    currency text not null,
    amount numeric(19, 4) not null,
    primary key (site_id, occurred_at, event_id)
) partition by range (occurred_at);

create table session_properties (
    workspace_id uuid not null,
    site_id uuid not null,
    session_id uuid not null,
    key text not null,
    kind smallint not null,
    text_value text,
    number_value numeric(19, 4),
    date_value timestamptz,
    updated_at timestamptz not null,
    primary key (site_id, session_id, key)
);

create table event_receipts (
    workspace_id uuid not null,
    site_id uuid not null,
    event_id uuid not null,
    received_at timestamptz not null,
    primary key (site_id, event_id)
);

create index event_receipts_received on event_receipts using brin (received_at);

create function ensure_event_partitions(month date) returns void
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

    perform pg_advisory_xact_lock(hashtext('ensure_event_partitions'));
    foreach parent in array array['events', 'event_properties', 'revenue'] loop
        execute format(
            'create table if not exists %I partition of %I for values from (%L) to (%L)',
            parent || '_' || to_char(first_day, 'YYYY_MM'),
            parent,
            first_day::timestamp at time zone 'UTC',
            next_month::timestamp at time zone 'UTC');
    end loop;
end
$$;

revoke all on function ensure_event_partitions(date) from public;
