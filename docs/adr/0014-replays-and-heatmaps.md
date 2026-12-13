# ADR-0014: Replays and heatmaps

Status: proposed (M5).

## Off until asked, and cheap until chosen

A site has a row in `site_recorders` once somebody who may manage sites has saved its settings; without it, or with both switches off, nothing is
recorded. The tracker does not ask for settings. The answer to a stored page view carries an invitation if the site records and the visitor is in the
sample, and only then does the tracker load `beam.recorder.js`. A site that records nothing pays 80 bytes.

The collector decides the sample from a hash of the session key and the UTC day, so all pages of a visit are in or out together and nothing has to be
remembered in the browser. A visit that runs past midnight UTC can be recorded in part.

## The pass

The invitation holds a pass: site, id and moment of the view, what may be sent, sealed with AES-GCM under a key derived from the installation secret.
It names a stored view, not a session, so the database says which session, visit and path a recording belongs to, and nobody can choose them. A pass
that is altered, older than 12 hours, for another part or for a view that is not stored is refused. The visitor cannot read their own session id from it.

## What never leaves the browser

| | Strict (default) | Moderate |
|---|---|---|
| Everything typed or chosen, also in text areas, hidden fields and editable elements | A filler of fixed length | The same |
| Passwords, payment and code fields, `data-no-record`, the site's own selectors, embedded frames | Left out: no text, no attributes, no events | The same |
| Text of the page and of its title | A star for each character | As it is |
| Placeholders, titles, alternative texts, labels | Dropped | As they are |
| Addresses of links and pictures, names, data attributes, query and hash | Dropped | The same |

- rrweb does the recording and masks first. `cleaning.ts` then rewrites every moment with a list of what may stay, so a new attribute is dropped until
  somebody allows it. It also closes gaps we found: values of hidden fields, the length of masked input, and changes inside an element marked later.
- What was left out keeps no size, because the width of an amount tells its digits. Fields and frames keep theirs; it comes from the layout.
- rrweb ignores an invalid selector silently, and would then leave nothing out. The recorder checks the selector first and does not start if it is broken.
- Pictures and the canvas are not recorded. The code for recording a canvas is removed when the script is built.
- Classes and ids of elements do leave the browser, because the layout depends on them. A drawing made of SVG paths does too. The settings page says how
  to leave out parts of a page.

## Storing

- One recording per visit, made of one stream per page load, in chunks of five seconds packed with gzip. A repeated chunk is stored once.
- Limits: 1 MB per chunk and 12 MB unpacked, 25 MB and 2,000 chunks per recording, 1 GB per site and day, the longest duration the site chose. A chunk
  is unpacked and read once before it is stored; times are computed by the server's clock and never lie before the view.
- Recordings do not take the path of events. A chunk is written before it is acknowledged, but is not spooled when the database is away: the recorder
  tries three times and then stops. ADR-0002 does not cover them.
- Clicks and the deepest scroll of a view are rows of their own, sent without a replay. The picture of a page is asked for when the newest one for its
  path and width is older than seven days, at most 1,000 per site.
- `RecordingCleanup` in the collector deletes every hour what is older than the site keeps. A recording with a name stays. Reset, deletion and moving of
  a site take recordings, pictures and interactions along; a reset also removes saved ones.
- A writer locks the session of the view before it writes and looks for the view again, so nothing is stored for a session that is being erased.

## Playing hostile content

Anybody can send a recording. It is treated like a page written by an attacker.

1. The browser of the viewer rebuilds it from a list of allowed moments, elements and attributes (`safety.ts`): no handlers, scripts, addresses, forms,
   frames, media or canvas commands.
2. It stands in a frame with `sandbox="allow-same-origin"` and nothing else: no scripts, forms, popups, downloads or navigation of the page around it.
3. That frame lies in `/replay-stage`, a document whose policy allows one script by nonce, inline styles and `data:` pictures, and no connection at all.
   The inner frame inherits the policy.

Each of 1 and of 2 with 3 is enough alone. `replay.spec.ts` plays a hostile recording, and writes raw hostile markup into the inner frame. No script
ran and no request left in either case. Recordings are handed out as `application/octet-stream` with a closed policy.

The stage has the origin of the dashboard, because a browser gives a frame inside an opaque one another origin, and rrweb could not reach it. A second
domain for it would be a further barrier.

## Shares

A share (ADR-0013) shows neither replays nor heatmaps: its database role has no grant on these tables, and every query of them refuses it. Showing
heatmaps there would be a decision of its own.

## Rejected

- Settings fetched by the tracker: a request from every page of every site.
- Pictures from the recorded site: the viewer's browser would tell the site who is watching, and a hostile recording could reach any address.
- Replays as the source of heatmaps: a site could not have heatmaps without replays.
- Partitions by month: each site keeps data for its own number of days.
