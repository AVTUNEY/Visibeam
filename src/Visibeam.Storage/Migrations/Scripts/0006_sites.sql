alter table sites
    add column reset_requested_at timestamptz,
    add column deleted_at timestamptz;

create index sites_waiting_for_erasure on sites (id) where reset_requested_at is not null or deleted_at is not null;

create policy erasure_reads on sites for select to current_user
    using (reset_requested_at is not null or deleted_at is not null);

create function sites_to_erase() returns table (workspace_id uuid, site_id uuid)
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select sites.workspace_id, sites.id from sites
    where sites.reset_requested_at is not null or sites.deleted_at is not null
    order by sites.id
$$;

revoke all on function sites_to_erase() from public;
grant execute on function sites_to_erase() to visibeam_web;

grant update (first_seen_at) on sessions to visibeam_web;
grant update (started_at, views, custom_events) on visits to visibeam_web;
grant select (deleted_at) on sites to visibeam_collector;
