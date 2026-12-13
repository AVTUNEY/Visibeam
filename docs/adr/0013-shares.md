# ADR-0013: Shares

Status: proposed (M4).

A share shows chosen reports of one site, link or pixel, or one board, at `/s/{token}` to people without an account. It can only be read.

## Finding a share

The token is 28 characters out of 31, about 138 bits, or a word the owner chose. It is stored as it is, because the owner copies the link again later.
`find_share(token)` is a `security definer` function that returns the ids of the workspace and the share, and only while the share is open: switched on,
not past its last day in its own time zone, its site not deleted.

## What an access of a share can do

`ShareDirectory` makes a `WorkspaceAccess` with a `SharedView`: no person, no name of the workspace, and no right of `WorkspaceRights`. Four layers keep
it inside its limits. Each one refuses what it does not know, so something added later is refused until somebody decides otherwise.

1. **Database role.** `TenantSessions` opens it through `open_share(share, revision)`, beside `open_workspace` for people, and then switches the
   transaction to the role `visibeam_share`. That role may read ten tables and change none. Its policies show the shared sites only, and only those event
   properties and notes that the owner released. These come from the row of the share, not from the caller. It may not read `sessions.distinct_id`, session
   properties, errors, segments, shares, people or workspaces. A new table has no grant.
2. **Queries.** A query that returns single visitors or single events calls `TenantSession.RefuseShares`. `ShareRefusalTests` runs every query class and
   expects a refusal, unless the class is on its list of summaries.
3. **Pages.** `SharePage` is the only route. It shows the same page components as the dashboard, and only those in `SharedPages`, if the owner chose
   their section. Exports, settings, segments and the command palette are not among them.
4. **Address.** `SiteContext.Limit` removes what the share does not allow: every filter or the period, filters by visitor id, by properties that are not
   released, by session properties, and by fields that no chosen section shows (`SharedFields`). Suggestions follow the same list, so a share of retention
   alone names no path. `ReportRunner.PrepareAsync` applies it again for every loader.

A goal or funnel that asks for a property that is not released is left out. Shown without its condition it would give a wrong number.

## The end of a share

Every change raises `revision`. `open_share` compares it on each query, so an open page reads nothing more after a change. `ShareSignal` makes open
pages of the same host load again at once; pages of other hosts ask every 15 seconds. A share goes with its site to another workspace (ADR-0012).

## Password

The password is hashed like that of a person. The right one is answered with a proof, a hash of the stored password hash, which is checked on every
opening. The cookie holds the proof sealed with the data protection keys (`ShareProofs`), so a copy of the database is not enough to make one while
`Protection:Secret` is set. A new password ends all proofs, and nothing has to be stored per visitor. The page that asks for the password, and the one that
says that a link does not work, have no circuit.

## Cookies

None, except one after a correct password: `share-{token}`, which holds the proof, is limited to the path of the share, cannot be read by scripts and ends
with the browser. It is `SameSite=Lax`. For a share that may be framed it is `SameSite=None; Secure; Partitioned`, because browsers send no other
cookie into a frame, and it stays separate for each embedding site. `ShareGate` removes every other `Set-Cookie` from the answer. Therefore:

- Days begin in the time zone of the person who made the share, for everybody. This also gives all viewers the same numbers.
- The language is that of the browser. The theme is fixed by the owner or follows the device.

## Frames

Everything answers `frame-ancestors 'none'`. A share lists origins, checked by `FrameOrigin`: scheme, host and port, no wildcard. `ShareGate` writes them
into the policy of that share's pages. The policy that the framework adds by itself is switched off, because it would refuse every other site; ours is
stricter everywhere else.

## Privacy of the address

`X-Robots-Tag: noindex`, `Referrer-Policy: no-referrer` and `Cache-Control: no-store` on every answer below `/s/`. Traces say `/s/*`. An address
(of IPv6 the first 64 bits) may ask for 60 unknown tokens in 10 minutes, then every share answers 429. Passwords: 10 in 5 minutes per address and 60 in 15
minutes per share. A circuit can open only the share of the request it began with, so it cannot be used for guessing.

## Boards

A share names what it shows through `shares.kind` and `SharedTarget`: a site, link or pixel, or a board (ADR-0015). Personal dashboards cannot be shared.
A board differs in four points:

- `open_share` takes the sites from the layout as it is now, so a part added later brings its site and a removed one takes it away. A site of another
  workspace stays closed, because the policies compare the workspace as well.
- `SharedParts` lists the kinds of parts that may be shown; a new kind is left out until it is added. No kind shows single visitors. A part, goal or funnel
  that uses an event property is left out until the owner releases the property. Releasing is a decision of its own: a board is made for colleagues.
- Titles and values are not links, because the reports behind them are not shared. There are no sections, filters or notes; the period can be fixed.
- An open page loads again when the board has changed.

## Changes to other decisions

ADR-0006 said that shares are static pages. They are prerendered with their numbers, but then use a circuit like the dashboard: the charts, the map and
the filters are the same components.

## Rejected

- Restrictive policies on the web role: every report of a person would pay for a check that only shares need.
- A signed token with the rights inside: it would stay valid after the share is switched off.
- Own pages for shares: each number would have a second place to be wrong.
