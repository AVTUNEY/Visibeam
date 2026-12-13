# ADR-0012: People, workspaces, moving sites and the audit log

Status: proposed (M6).

## Two kinds of role

A person has one role for the installation (view only, standard, administrator) and one in each workspace (view only, member, manager, owner).
`WorkspaceRights` is the only place that says what a workspace role may do; the settings page shows the same table in words.

- View only for the installation wins over every workspace role. `WorkspaceDirectory` and the database apply it, so no service has to remember it.
- An administrator manages people, workspaces and settings, and is not a member of anything by that. Reports need a membership.
- The first owner is the first administrator. There is always one administrator who can sign in, and every workspace with other members keeps an owner
  who can act: its only owner cannot be disabled, made view only or deleted before an administrator appoints another member.
  An owner whose account is disabled or view only does not count.

## An access is checked each time it is used

Pages stay open for hours, so a `WorkspaceAccess` can be older than the last change of a role. `TenantSessions` opens a person's session through
`open_workspace(workspace, person, role)`. It sets the workspace only if the person still holds at least that role and is not disabled. Otherwise the
session points at nowhere and opening it fails with `AccessChangedException`. This costs no extra round trip. Open pages also ask every 15 seconds
and reload.
Services that change members lock the workspace row first and read the role again, so two owners cannot both leave.

## Invitations and one-time links

When a membership ends, for whatever reason, that person is refused every invitation that existed at that moment, so an old link does not bring
somebody back. A one-time link for a password lets an administrator into that person's account. It is therefore written into the log of the
installation and into the log of every workspace of that person.

Both are random secrets of which the database keeps the hash. They are shown once. An invitation names one workspace and one role below owner,
never changes the role of a member, and dies with the rights of the person who made it. It needs an existing account: being able to invite does
not mean being able to add people to the installation. Opening a link changes nothing, because mail scanners open links; only the form does.

A forgotten password is answered before the address is looked up. The work happens in the background, so neither text nor time tells whether an
account exists. The link in the mail starts with `Mail:PublicUrl`, never with the host of the request. Without that setting or `Mail:Folder` the page
says that this installation cannot send mail.

With the password form off, administrators can still sign in with a password, so nobody is locked out by a switch.

## Administration

`administered_workspaces(person)` returns ids, and only to an administrator. Each lookup then opens one `TenantSession` per workspace.

## Moving a site

1. `begin_site_move` changes the workspace of the site in one transaction and takes along every table that refers to a site or workspace with a
   foreign key: segments, notes, and whatever later features save per site. The old workspace loses the site at once.
2. `SiteMove` moves the collected rows in pieces of 5,000 rows or 500 visitors and rests as long as each piece took. Numbers in the new
   workspace grow until it is done, and the pages say so.
3. The event writer takes the workspace from the site in the statement that stores the receipt, not from the batch. Spooled events and collectors
   with an old list of sites are therefore right as well.
4. A batch that began before the change can still commit rows for the old workspace. The move ends only after a full pass that began at least one
   minute later.

Resetting or deleting a moved site waits until the move is done. A table with `site_id` and `workspace_id` needs the policy `site_moves`;
`SiteMoveTests` fails for a new one that lacks it.

Rows change their workspace only inside `security definer` functions that check the mark on the site. A policy for the web role that allowed it would be
part of every report query and slow it down.

## Deleting a workspace

Memberships and invitations go at once, its sites are marked as deleted (ADR-0008), and the workspace row follows when the last site is gone.

## Audit log

Entries are written in the transaction of the action they describe. The web role may insert and read them, not change or delete them. They hold
names as they were, and no IP addresses. Sign-ins belong to the installation and are shown to administrators only. A failed sign-in names the
account if there is one, never what was typed. The log of a workspace goes with the workspace; its deletion stays in the log of the installation.
