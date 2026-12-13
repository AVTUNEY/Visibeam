alter table sites
    add column kind smallint not null default 0,
    add column slug text,
    add column destination text,
    add constraint sites_kind check (
        (kind = 0 and slug is null and destination is null)
        or (kind = 1 and slug is not null and destination is not null)
        or (kind = 2 and slug is not null and destination is null));

create unique index sites_slug on sites (kind, slug) where slug is not null;

grant select (kind, slug, destination) on sites to visibeam_collector;
