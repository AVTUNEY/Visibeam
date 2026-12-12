create table installation (
    id smallint primary key default 1 check (id = 1),
    setup_code_hash bytea,
    completed_at timestamptz
);

insert into installation (id) values (1);

create table people (
    id uuid primary key,
    email text not null,
    display_name text not null,
    password_hash text not null,
    theme text not null default 'system',
    culture text,
    time_zone text,
    created_at timestamptz not null
);

create unique index people_email on people (lower(email));

create table sign_in_sessions (
    id uuid primary key,
    person_id uuid not null references people (id) on delete cascade,
    token_hash bytea not null unique,
    created_at timestamptz not null,
    last_seen_at timestamptz not null,
    expires_at timestamptz not null
);

create index sign_in_sessions_person on sign_in_sessions (person_id);

create table workspaces (
    id uuid primary key,
    name text not null,
    slug text not null unique,
    created_at timestamptz not null
);

create table memberships (
    workspace_id uuid not null references workspaces (id) on delete cascade,
    person_id uuid not null references people (id) on delete cascade,
    role smallint not null,
    created_at timestamptz not null,
    primary key (workspace_id, person_id)
);

create index memberships_person on memberships (person_id);

create table sites (
    id uuid primary key,
    workspace_id uuid not null references workspaces (id) on delete cascade,
    name text not null,
    domain text not null,
    created_at timestamptz not null,
    data_from timestamptz
);

create index sites_workspace on sites (workspace_id);
