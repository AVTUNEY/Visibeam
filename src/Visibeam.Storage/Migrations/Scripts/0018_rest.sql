create table reserved_slugs (
    kind smallint not null,
    slug text not null,
    workspace_id uuid not null,
    reserved_at timestamptz not null default now(),
    primary key (kind, slug)
);

alter table sites no force row level security;

insert into reserved_slugs (kind, slug, workspace_id)
select kind, slug, workspace_id from sites where slug is not null;

alter table sites force row level security;

alter table reserved_slugs enable row level security;
alter table reserved_slugs force row level security;

create policy slug_keeper on reserved_slugs to current_user using (true) with check (true);

create function reserve_slug() returns trigger
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
    holder constant uuid := case when tg_op = 'UPDATE' and old.slug = new.slug and old.kind = new.kind then old.workspace_id else new.workspace_id end;
begin
    insert into reserved_slugs as reserved (kind, slug, workspace_id) values (new.kind, new.slug, new.workspace_id)
    on conflict (kind, slug) do update set workspace_id = excluded.workspace_id where reserved.workspace_id = holder;
    if not found then
        raise exception 'The address belongs to another workspace.' using errcode = 'unique_violation', constraint = 'sites_slug';
    end if;

    return new;
end
$$;

revoke all on function reserve_slug() from public;

create trigger sites_reserve_slug before insert or update of kind, slug, workspace_id on sites
for each row when (new.slug is not null) execute function reserve_slug();
