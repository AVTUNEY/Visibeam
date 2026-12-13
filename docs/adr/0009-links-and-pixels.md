# ADR-0009: Links and pixels are sites

Status: proposed (M3).

A tracked link has a short address that leads to any page and counts each click. A tracking pixel is an invisible image that counts each time it is
shown. Both need the reports, filters, segments, exports, reset and deletion of a site.

## Storage

A link or a pixel is a row in `sites`. Three columns tell them apart: `kind` (0 website, 1 link, 2 pixel), `slug` and `destination`. A check keeps a
website without slug, a link with slug and destination, and a pixel with a slug only. `domain` of a link is the host of its destination, of a pixel
it is empty. A click and a shown pixel are events of the kind view, with the path `/q/{slug}` or `/p/{slug}`.

Everything that takes a site id therefore works for them without a change: row-level security, report queries, segments, notes, sessions, exports,
`SiteErasure`, receipts and the spool. What differs is decided in few places:

- `SiteService.ListAsync` returns websites only, `TrackedAddressService.ListAsync` one of the other kinds. `FindAsync` finds all.
- `SiteService.ChangeAsync` changes websites only, `TrackedAddressService.ChangeAsync` only the kind it is given.
- The overview of a link or pixel leaves out pages, languages and screens, because a request for an address has none of them.
- `POST /api/collect` does not know their ids. Only a click or a shown image can add to their numbers.

## Slugs

- 3 to 64 letters, digits, hyphens and underscores, stored in lower case and found in any case, because people type them from paper.
- Without a choice we draw 12 characters from 31 that cannot be confused, about 59 bits.
- Unique per kind in the whole installation, by a unique index, which also holds across workspaces. A taken slug is refused with a message. That tells
  somebody that the address exists, and so does opening it.
- A slug belongs to the workspace that used it first, for good. After a change or a deletion the old address stops working, but nobody else can take
  over what is still printed somewhere. The workspace itself can use it again: a changed one at once, a deleted one when the removal of its data ends,
  at least a minute later.
- A trigger on `sites` keeps `reserved_slugs`, so no path around it exists. The hosts cannot read that table; a foreign slug is refused exactly like a
  slug in use. It holds kind, slug, workspace and time, and nothing about visitors.
- A moved link takes its current slug with it. Earlier slugs stay with the workspace that had them. When a workspace is removed, its slugs stay
  reserved for nobody. Only the owner of the database can free one, by deleting its row.

## Answering

1. The collector keeps all links and pixels in memory with the sites and reads them again every 15 seconds. A known slug needs no database. When the
   database is away, the last list stays in use. A slug that is not in the list makes it read again, at most once a second.
2. The click goes through the same factory, queue, batch and spool as every event (ADR-0002), with the same rules for bots, blocked networks and
   client addresses. Bots are led on, but not counted. So are `HEAD` requests, with which programs check links.
3. The answer waits until the click is stored or spooled, but at most 250 milliseconds. After that the click stays in the queue and the visitor goes on.

This is weaker than ADR-0002 in two cases, because a browser that follows a link cannot send it again: a full queue loses the click, and so does a
crash after the 250 milliseconds and before the write. A full queue counts in `collector.rejected`. A visitor who waits for a
page that does not come would be worse.

## Redirect

`302` with `Cache-Control: no-store`, so every click is seen and a changed destination applies at once. The `Location` is the stored destination
and nothing else: no query, host or header of the request reaches it. A destination is `http` or `https`, has no user name in it, and is stored in a
form that fits a header. The pixel answers a transparent GIF of one pixel, also never kept by a browser.

## Rejected

- Own tables and own event kinds: every query, filter, export and the removal of data would need a second form, and each is a chance to forget the
  workspace.
- A permanent redirect: browsers keep it, and later clicks are neither counted nor led to a new destination.
- Handing the query of the click on to the destination: useful for campaigns, but it lets a stranger change what our address opens.
