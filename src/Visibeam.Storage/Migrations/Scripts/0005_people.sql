alter table people enable row level security;
alter table people force row level security;

create policy account_services on people to visibeam_web
    using ((select current_workspace()) is null)
    with check (true);

create policy workspace_members on people for select to visibeam_web
    using (id in (select person_id from memberships where workspace_id = (select current_workspace())));

alter table sign_in_sessions enable row level security;
alter table sign_in_sessions force row level security;

create policy account_services on sign_in_sessions to visibeam_web
    using ((select current_workspace()) is null)
    with check ((select current_workspace()) is null);
