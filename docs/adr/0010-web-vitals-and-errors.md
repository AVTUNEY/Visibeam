# ADR-0010: Web vitals and errors

Status: proposed (M5).

## Collecting

- Both are off until the site owner adds `data-vitals` or `data-errors`. Each lives in its own script, which the tracker loads from its own address, so
  a page that uses neither pays a few hundred bytes. The tracker keeps errors that happen before the second script is there.
- They are sent to the same address as events, as the kinds `vitals` and `error`, and take the same path: validation, queue, batch, receipt, spool. The
  guarantees of ADR-0002 hold for them. One exception: above the limit of errors per minute a site gets 429, nothing is stored and nothing is spooled.
- A view is measured once and sent when the page is hidden or the next view begins. The payload says how long ago the view began, at most a day, and the
  collector stores the measurement at the moment of the view. Paint and server times exist only for real page loads, because browsers do not
  report them for a navigation inside an app; such a view has layout shift and interaction only.

## Storing

- `vitals` and `error_occurrences` are partitioned by month like `events` and have the same columns for page, campaign and visitor. A report reads
  them `as events`, so every filter, segment and cohort works unchanged.
- They belong to the session and the visit of their moment. They never count as a page view and never make a visit longer. Where no visit is within
  reach, one begins without views; it counts as soon as a view joins it.
- Their partitions have a function of their own, called in a separate transaction. Reports lock `vitals` before `events`, and one function for all tables
  would take the locks in the other order.
- `error_issues` holds one row per issue with its status, first and last moment. The writer changes it in the same transaction as the occurrences.

## Grouping

The id of an issue is a hash of the site and of one of these, in this order: the fingerprint the caller gives; the name of the error and the first eight
frames; the name and the message without numbers, ids and quoted words. Of a frame the file counts without host query and content hash, and the last part of the
function name. Line and column count only where that name has fewer than three letters, as in minified code. The rule has a version inside the hash.

## Secrets

Error text is scrubbed in the browser and again in the collector, before the queue, so no secret reaches the spool, the database or a log: values in query
strings, logins in addresses, email addresses, bearer and signed tokens, keys with known prefixes, any run of 32 or more letters and digits with a digit in it,
card numbers, and whatever follows a name such as `password`. Tags with such a name are dropped. Page and referrer lose their query. Patterns have
bounded repeats and a time limit; text that exceeds it is replaced as a whole. The scrubbing is a safety net, not a promise: a name or a street in a
message is not recognised.

## Status

A resolved issue opens again when an occurrence is younger than the moment it was resolved. An ignored one stays ignored. Viewers see the status,
members change it.

## Rejected

- Storing both as events: every report would have to exclude them (ADR-0005).
- Counting errors in the database to limit them across collectors: a write per refused error is what the limit should avoid.
- Grouping by exact line and column: every release would start all issues again.
