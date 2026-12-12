create function current_workspace() returns uuid
language sql stable parallel safe
as $$ select nullif(current_setting('app.workspace_id', true), '')::uuid $$;

create function current_person() returns uuid
language sql stable parallel safe
as $$ select nullif(current_setting('app.person_id', true), '')::uuid $$;

do $$
declare
    tenant_table text;
begin
    foreach tenant_table in array array[
        'sites', 'sessions', 'visits', 'events', 'event_properties', 'revenue', 'session_properties', 'event_receipts'
    ] loop
        execute format('alter table %I enable row level security', tenant_table);
        execute format('alter table %I force row level security', tenant_table);
        execute format(
            'create policy workspace_boundary on %I to visibeam_web
             using (workspace_id = (select current_workspace()))
             with check (workspace_id = (select current_workspace()))',
            tenant_table);
    end loop;

    foreach tenant_table in array array[
        'sessions', 'visits', 'events', 'event_properties', 'revenue', 'session_properties', 'event_receipts'
    ] loop
        execute format('create policy collector_writes on %I to visibeam_collector using (true) with check (true)', tenant_table);
    end loop;
end
$$;

create policy collector_reads on sites for select to visibeam_collector using (true);

alter table workspaces enable row level security;
alter table workspaces force row level security;
alter table memberships enable row level security;
alter table memberships force row level security;

create policy workspace_boundary on memberships to visibeam_web
    using (workspace_id = (select current_workspace()))
    with check (workspace_id = (select current_workspace()));

create policy own_memberships on memberships for select to visibeam_web
    using (person_id = (select current_person()));

create policy workspace_boundary on workspaces to visibeam_web
    using (id = (select current_workspace()))
    with check (id = (select current_workspace()));

create policy own_workspaces on workspaces for select to visibeam_web
    using (id in (select workspace_id from memberships where person_id = (select current_person())));

grant usage on schema public to visibeam_web, visibeam_collector;

grant select, insert, update, delete on people, sign_in_sessions to visibeam_web;
grant select, update on installation to visibeam_web;
grant select, insert, update, delete on workspaces, memberships, sites to visibeam_web;
grant select, delete on sessions, visits, events, event_properties, revenue, session_properties, event_receipts to visibeam_web;

grant select (id, workspace_id) on sites to visibeam_collector;
grant select, insert, update on sessions, visits, session_properties to visibeam_collector;
grant select, insert on events, event_properties, revenue to visibeam_collector;
grant select, insert, delete on event_receipts to visibeam_collector;
grant execute on function ensure_event_partitions(date) to visibeam_collector;
