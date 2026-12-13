create table refused_invitations (
    invitation_id uuid not null references invitations (id) on delete cascade,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    person_id uuid not null,
    primary key (invitation_id, person_id)
);

alter table refused_invitations enable row level security;
alter table refused_invitations force row level security;

create policy workspace_boundary on refused_invitations to visibeam_web
    using (workspace_id = (select current_workspace()))
    with check (workspace_id = (select current_workspace()));

create policy membership_ends on refused_invitations to current_user using (true) with check (true);

grant select on refused_invitations to visibeam_web;

create function refuse_open_invitations() returns trigger
language plpgsql
security definer
set search_path = public, pg_temp
as $$
begin
    insert into refused_invitations (invitation_id, workspace_id, person_id)
    select invitations.id, invitations.workspace_id, old.person_id from invitations where invitations.workspace_id = old.workspace_id
    on conflict do nothing;
    return null;
end
$$;

revoke all on function refuse_open_invitations() from public;

create trigger membership_ended after delete on memberships for each row execute function refuse_open_invitations();

create function subscribed_workspace(item uuid) returns uuid
language sql stable
security definer
set search_path = public, pg_temp
as $$
    select workspace_id from alert_rules where id = item
    union all
    select workspace_id from report_schedules where id = item
    limit 1
$$;

create policy subscription_lookup on alert_rules for select to current_user using (true);
create policy subscription_lookup on report_schedules for select to current_user using (true);

revoke all on function subscribed_workspace(uuid) from public;
grant execute on function subscribed_workspace(uuid) to visibeam_web;
