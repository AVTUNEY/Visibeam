# ADR-0003: Sessions, visits and identity without cookies

Status: accepted (M0). The visit rule differs from the reference; see `docs/DEVIATIONS.md` D1.

## Session

`session_id` is a keyed hash (HMAC-SHA-256, truncated to 128 bits) of site, client IP, user agent and the salt period. The key is the
installation secret. The salt period is a month by default, or a week, a day, or never. A client salt is mixed in only if the
installation allows it. The IP address is used for the hash and for geolocation, then dropped. It is never written or logged.

The period comes from the event's own time in UTC, so imported history gets the same sessions as live traffic would have.

## Identify

An identity belongs to a session; it does not create one where a session exists.

| Session has | Event carries | Result |
|---|---|---|
| no identity | `ada` | The session becomes `ada`'s. Earlier anonymous activity stays in it |
| `ada` | `ada` or none | Same session |
| `ada` | `bob` | A separate session for `bob`, hashed from the first one and the identity |

The writer inserts missing sessions and then locks all sessions of the batch, both in id order, before it applies this rule and the visit
rule. Two collectors therefore cannot claim one session for two identities, start two visits for one moment, or deadlock. The reference needs
a client token to reach this result; ours does not depend on the client at all.

## Visit

A visit ends after 30 minutes without activity. The writer keeps `visits (session_id, started_at, ended_at)` and places each event:
it joins a visit if it lies within 30 minutes of it, otherwise it starts a new one. Events are placed in time order within a batch.
Late and historical events use the same rule against stored visits. An event that would bridge two visits joins the earlier one;
visits are never merged, so a reported number cannot shrink afterwards.

## Consequences

- The writer reads sessions and recent visits for a batch: two set-based queries per batch, none per event.
- Session attributes (browser, place, screen) are those of the session's first event.
- A visitor who changes network or browser is a new visitor. That is the price of not using cookies, and the documentation says so.
