# Metric definitions: what changed, alerts and email reports

Part of [metrics.md](metrics.md). Names and numbers have the meaning they have there.

## What changed

Explains the difference of one headline number, visitors or page views, between the range and the period it is compared with. Looked at: channel,
referrer, page (not for links and pixels), country, device, browser and campaign. Everything can be recomputed from the two lists of a value.

`n` and `b` are the number now and before, of one value; `N` and `B` those of the whole site with the same filters. A number has a *chance part*:
for visitors the number itself, for page views the sum of the squares of the views of each visitor, because one busy visitor is one coincidence
and not sixty. `v(x)` is the chance part of `x`.

1. **The total.** `N - B` is more than normal variation if it is at least `3 * sqrt(v(N) + v(B))`. Otherwise we say that such a difference is normal.
2. **A value is listed** if all of this holds:
   - `n - b` is at least `3 * sqrt(v(n) + v(b))`, so chance alone does not explain it;
   - it is at least 2% of the larger of `N` and `B`, so it matters;
   - it moved differently from the rest. The rest is `N - n` now and `B - b` before, its pace `p = (N - n) / (B - b)`, or 1 if there was no rest
     before. At that pace the value would now be `b * p`. The distance `n - b * p` has the same sign as `n - b` and is at least three times
     `sqrt(v(n) + p² v(b) + (b / (B - b))² (v(N - n) + p² v(B - b)))`. Without any rest a value is everybody and explains nothing.
3. **Contribution.** The difference `n - b`, and as a share `(n - b) / (N - B)`. The page shows the share only
   from 0% to 100%: a value that moved against the total, or by more than all of it, has a difference and a sentence, but no share.
   There is no share while the total is within normal variation.
4. **The list** has the largest differences first, at most two per field and six in all. Only the 50 largest differences of a field are tested. Rows
   overlap: the visitor of a campaign is also the visitor of a channel.

Example: 1,000 visitors before and 1,400 now, email from 0 to 400, everything else unchanged. Normal variation is `3 * sqrt(2400)` = 147, so the total
moved. Email moved by 400, its limit is `3 * sqrt(400)` = 60, the rest stood still: +400, 100%. If instead all countries grow by 40%, none is listed.

The method knows chance, not the calendar: a holiday or a weekend in only one of the periods is shown as a movement. Nothing is explained when the
period before is empty.

## Alerts

A rule looks at one window: an hour from full hour to full hour, or a calendar day, in the time zone stored with the rule. That is the zone of the
workspace owner, or of whoever created the rule if the owner has none. When a clock changes, the repeated hour is two windows, a skipped hour none, a
day has 23 or 25 hours, and a change by half an hour makes one window of 90 minutes.

- **Numbers**: visitors, page views and bounce rate as on the overview with the window as range; an event is the number of custom events of that name.
- **Above, below**: strictly more or less than the number. A window without visits has no bounce rate and never fires.
- **Unusual**: compared with the same weekday, and hour, of the 8 weeks before, by the local clock. Weeks before the first event of the site, weeks in
  which the hour did not exist, and for the bounce rate weeks without visits are left out. At least 4 must remain. Normal is their median `m`. The
  usual spread is the larger of `1.4826 *` the median distance from `m`, and the part of chance: `sqrt(max(m, 1))` for counts,
  `0.5 / sqrt(visits of the window)` for the bounce rate. Unusual is further than three spreads from `m`.
- A window is checked once, five minutes after its end. Events that arrive later do not change it. After an interruption the last 48 hours or 7 days
  are made up. Windows that began before the first event of the site are not judged. A paused rule skips what happens meanwhile.

## Email reports

A week runs from Monday to Sunday and is sent on Monday, a month is sent on the first, at the chosen hour in the time zone of the schedule (chosen as
for alerts). The numbers, lists and the explanation are those of the overview for these days, compared with as many days before.
