# Metric definitions

The single definition of every number Visibeam shows. Names in code follow these names.

## Building blocks

- **Range**: the start is included, the end is not. Buckets are calendar units in the viewer's time zone, so a day can have 23 or 25 hours.
- **Page view**: an event of kind `view`. Link clicks and pixel views count as views in the reports of their own link
  or pixel, where they are called clicks and views. Every click is a view, so a visit with one click is a bounce of zero seconds.
- **Custom event**: an event of kind `custom`. It has a name.
- **Visitor**: a distinct session. Sessions are pseudonymous and rotate with the salt period (ADR-0003).
- **Visit**: activity of one session without a gap of more than 30 minutes (ADR-0003). Visits are never merged afterwards: if a late event
  fills the gap between two stored visits, it joins the earlier one and both remain. Later events continue the visit that started last.
- **Active visitors**: distinct sessions with any event, of any kind, in the last five minutes. Filters do not apply.

## Headline numbers

Computed over the events that are in the range and match the filters, grouped by visit. A visit counts only if it has at least one
matching page view.

| Metric | Definition |
|---|---|
| Page views | Matching page views in visits that count |
| Visitors | Distinct sessions of visits that count |
| Visits | Visits that count |
| Bounces | Visits with exactly one page view and no custom event |
| Bounce rate | Bounces divided by visits; no value when there are no visits |
| Visit duration | Sum of whole seconds between the first and last matching event of each visit, divided by visits |

Custom events extend a visit's duration and prevent a bounce.

## Series

- **Page views per bucket**: count of matching page views.
- An hour that the clock repeats in autumn is two buckets, and a skipped hour is none.
- **Visitors per bucket**: distinct sessions with a matching page view in that bucket. Buckets do not add up to the total.

## Lists

Each row counts distinct visitors with at least one matching page view for that value. Empty values are left out.

| List | Value |
|---|---|
| Pages | Path including the hash |
| Entry and exit pages | Path of the first and last page view of the visit inside the range |
| Referrers | Referring domain without `www.`; never the site's own hostname |
| Channels | First known channel among the matching page views of the visit, otherwise direct. Rules below |
| Languages | First two letters, lower case. A filter compares the same two letters |
| Regions, cities | Kept apart by country |
| Hostnames, tags, query strings | As collected with the page view |
| Pages with query | Path, and after a question mark the query string if there is one. The same page with another query is another row |
| Referrer brands | Brand of the referring domain, from `src/Visibeam.Domain/Events/ReferrerBrands.cs`, matched by whole labels; otherwise the domain itself |

## Numbers per value: full lists and breakdown

Each row holds the headline numbers of the events that have the value, or the combination of up to four values: the same numbers the overview shows
when it is filtered by them. So the bounce rate of a page is the share of its visits with one view of that page and no event on it, and its time
runs between the first and last event on it. Rows do not add up to the total, because a visitor can be in several rows.

- Channels are the exception while other filters apply: the list takes them from the matching page views, the filter from the whole visit.
- Full lists leave out empty values. The breakdown keeps them as "not set", which cannot be clicked.
- "Visit with event" as a field repeats a visit for each of its event names.

## Campaigns

The numbers per value above, for the UTM source, medium, campaign, content and term of the events, or for two of them together. Events without any of
the chosen parameters are left out; with two, the missing one is "not set". Values keep the case they were sent in.

## Revenue

An order is a custom event with an amount above zero and a currency. Amounts are exact decimals with four places. Every number belongs to one currency;
amounts in two currencies are never added. Without a choice it is the currency with the most orders in the range.

| Number | Definition |
|---|---|
| Revenue, orders | Sum and count of the orders in the range made by matching visitors |
| Matching visitors | Distinct sessions with any event, custom ones included, that matches the filters. So a filter by referrer keeps everything its visitors bought |
| Average order | Revenue divided by orders; no value without orders |
| Buyers | Distinct sessions with an order |
| Revenue per visitor | Revenue divided by matching visitors |
| Over time | At the time of the order, for all events or one; the running total adds the buckets up |
| By source, place or device | All orders of a buyer count for the buyer's first event in the range. If the filters name a source, the first event that matches it comes before others. The channel and entry page are those of that event's visit. Orders without a value are shown as such, so the rows add up to the revenue |

## Attribution

The goal is a custom event by name or a view of a path, in the range and matching the filters. Each visitor counts once.

| Number | Definition |
|---|---|
| Visitors, visits, times | Distinct sessions and visits that reached the goal, and how often |
| Click | An event in the range that names a source: a referring domain, a UTM value or a click ID |
| First click, last click | The earliest or latest click of the visitor up to the last time they reached the goal, that moment included |
| Referrer, ad platform, campaign values | Taken from the credited click, so one visitor can be in several lists |
| From a known source | Visitors with a click, divided by the visitors who reached the goal |

Ad platforms are recognised by click ID. Meta's also appears on unpaid links, so its row is not called ads.

## Comparison by value

Both periods are computed as above and joined by value. A value that exists in only one period has zero in the other, and shows "only now" or
"only before" instead of a percentage. The difference is now minus before, in visitors or page views.

## Exports

The same queries without paging. Rates are fractions, time is seconds, and numbers do not depend on the language. Codes stand beside their names.

The event log, sessions, buyers and property tables export every row that the filters and the search of the table leave, newest or in the order of the
page, not only the page shown. Property files have one column per name, the 500 most frequent; the rest share the last column. `revenue.csv` holds every
list of the revenue page in one currency and `attribution.csv` every list of the chosen model; each list adds up on its own, so never add up the file.
Moments are in the viewer's time zone.

## Events

Counted over the custom events that match the filters, for all names or for the chosen one. A visit needs no page view here.

| Number | Definition |
|---|---|
| Events | Custom events |
| Visitors, visits | Distinct sessions and visits with such an event |
| Different events | Distinct names |
| Share of a name | Its events divided by all custom events in the range |
| Event log | Custom events and views, newest first. Search looks in the name of an event and in the path of a view. The newest 10,000 can be paged |

## Properties

A property belongs to a custom event, or to a visitor through identify. The same name with two types is two properties.

| Number | Definition |
|---|---|
| Occurrences of a name | Custom events, or visitors, in the range that carry it |
| Values | Occurrences per value. Share is of all occurrences; for lists, of all items |
| Values over time | At the time of the event; for a visitor, at the first matching event in the range |
| Statistics of a number | Count, smallest, average, largest and sum. Median and 95th percentile interpolate between neighbours |
| Dates | Occurrences per calendar unit of the date itself, in the viewer's time zone |

## Segments and cohorts

- **Segment**: a saved set of filters. It gives the same numbers as the filters themselves.
- **Cohort**: visitors who viewed one page, or did one custom event, in a period, and whose event matches the cohort's filters. A report with a
  cohort counts everything these visitors did in the range of the report. A relative period moves with today.
- **Visitors of a segment or cohort** in its list: the visitors that the overview shows with it for the last 30 days.

## Site list

- **Visitors, last 7 days**: distinct sessions with a page view today or on the six days before, in the viewer's time zone.
- **Line**: the same per half day, from midnight and from noon by the local clock, up to now. Half days do not add up to the total.

## Notes

A note belongs to a moment or to a whole day. A day is a date, the same in every time zone. On the chart a note stands at the bucket it falls in.

## Channel rules, version 2

Checked in order on the event's query string, referrer and UTM values, ignoring case. The exact lists of parameters and domains are in
`src/Visibeam.Ingestion/Enrichment/ChannelRules.cs`; parameters match whole names and domains match whole labels, so `target.com` is not
`t.co`. "Paid" applies if the medium starts with `p` or
contains `ppc`, `retargeting` or `paid`; otherwise the channel is organic.

1. Paid ads: a paid parameter in the query string, such as `gclid`, `msclkid`, `ttclid`, `li_fat_id`, `twclid` or `utm_medium=cpc`. `fbclid`
   is not one of them, because it is added to unpaid links too
2. Referral: medium contains `referral`, `app` or `link`
3. Affiliate: medium contains `affiliate`
4. SMS: medium or source contains `sms`
5. AI assistant: referrer is a known assistant
6. Email: referrer is a mail service
7. Search, paid or organic: referrer is a search engine, or medium contains `organic`
8. Social, paid or organic: referrer is a social network
9. Email: medium contains `mail`
10. Shopping, paid or organic: referrer is a marketplace, or medium contains `shop`
11. Video, paid or organic: referrer is a video site, or medium contains `video`
12. Referral: any other external referrer

## Sessions

Computed over all events that are in the range and match the filters, custom events included.

| Metric | Definition |
|---|---|
| Visitors, visits | Distinct sessions and visits with any matching event. A visitor who only sent a custom event counts here, because the list shows them, but not in the headline numbers |
| Page views, events | Matching page views; matching custom events |
| Countries | Distinct known countries of those events |
| Row of a session | Visits, page views, events, first and last activity inside the range. One row per session, latest activity first |
| Session profile | The whole session without range and filters. Time is the sum of the whole seconds between the first and last event of each visit |
| First referrer | Referring domain of the earliest event that has one |
| Weekly traffic | Distinct sessions with a matching page view in that weekday and hour of the viewer's time zone, over the whole range. An hour that the clock repeats is one cell |

## Realtime

The current minute and the 29 before it. The numbers are those of "Sessions" over this window, the lists those of "Lists", the chart is the series
by minute. "Here now" is the same as visitors, over the last five minutes; unlike "active visitors" it follows the filters.

## Goals

A goal is a page or an event. A star in its name stands for any text, all other characters for themselves.

| Number | Definition |
|---|---|
| Visitors | Distinct sessions with any matching event in the range, custom events included |
| Converted | Those of them with a matching event that reaches the goal. Views reach a page, custom events an event |
| Conversion rate | Converted divided by visitors; no value without visitors |
| Completions | Matching events that reach the goal |
| Median time | Lower median of whole seconds from a visitor's first matching event in the range to the first one that reaches the goal |
| Over time | Visitors at the bucket of their first matching event |
| Split | By the device, browser, system or country of a visitor's first matching event; the ten most common values |

## Funnels

2 to 8 steps of pages and events, with the same names as goals. An event step can have up to five property conditions, and all have to match.

- A visitor reaches a step with an event that matches it and comes after an event with which they reached the step before, not later than the
  allowed time. The time counts from step to step, not from the start. Events are ordered by time, then by id, across visits.
- Every step needs an event of its own. Other events may lie between two steps, unless the funnel is strict: then the step must be the very next
  view or custom event of the visitor.
- Filters choose who enters: they apply to the event of the first step only.
- **Entered, completed**: distinct sessions that reach the first and the last step. **Conversion rate**: completed divided by entered.
- **Left**: visitors of the step before minus visitors of this step, as a share of the step before.
- **Median time** of a step: lower median of each visitor's shortest time, in whole seconds, from the step before. Of the funnel: the same from the
  first step to the last.
- Over time: visitors at the bucket of their first entry. Split: by the value at that entry.

## Journeys

The first 2 to 7 steps of each visit: its matching views and custom events in order. The same page or event several times in a row is one step.
Start is the first step. End is the last of these steps, so a longer visit ends where the steps end. The picture counts all visits: the eight most
common places of every step, and the rest together. Between two steps it draws only moves with at least a quarter of the
visits of the strongest one, and says how many it leaves out. Shares are of the visits shown. The table has the 100 most common paths.

## Retention

Visitors by the calendar day, in the viewer's time zone, of their first matching event in the range. Day n counts those with any activity, filters
aside, n calendar days later, up to 31 and inside the range. Days that have not come yet are empty. A session rarely outlives its salt period.

## Web vitals

Measured in the browser, one measurement per page view, only where the site owner switched it on. Computed over the measurements whose view lies in
the range and that match the filters. A measure that a browser does not report is missing, not zero.

| Metric | Definition |
|---|---|
| LCP, FCP, TTFB | Milliseconds from the start of the navigation, or from activation after prerendering. Only for page loads, not for navigation inside an app, and paint only if the page was visible until then |
| INP | Longest interaction of the view, leaving out one for every 50 |
| CLS | Largest window of layout shifts: gaps under 1 s, at most 5 s long |
| Median, 75th and 95th percentile | `percentile_cont`, which interpolates between neighbours |
| Rating | Of the 75th percentile. Good up to, poor above: LCP 2.5 s and 4 s, INP 200 and 500 ms, CLS 0.1 and 0.25, FCP 1.8 s and 3 s, TTFB 800 ms and 1.8 s. Between them: needs work |
| Page views | Measurements that have this measure |

Values above 60 seconds, or 100 for CLS, are left out.

## Errors

| Metric | Definition |
|---|---|
| Errors | Occurrences in the range that match the filters |
| Affected visits | Distinct visits with such an occurrence |
| Issues | Distinct issues of those occurrences. How errors become issues is in ADR-0010 |
| First and last seen | Over all time, whatever the range |
| Returned | Resolved, and then happened again after that moment |

## Replays and heatmaps

Both count only the visits that were in the sample, never all visits. Filters, segments and cohorts choose visits with a matching event in the
range. In heatmaps a page filter names the page itself instead.

| Metric | Definition |
|---|---|
| Replays of a period | Recordings that began in it. Saved ones are listed whatever the period |
| Length | First to last recorded moment of the visit, with the pauses between, in whole seconds |
| Pages of a replay | Views of the visit from the first recorded one to the end of the recording |
| Clicks | Clicks with the main button, up to 500 per view, outside elements that are left out |
| Visits of a page | Distinct visits with a click, or with a measured scroll depth, on it |
| Scroll depth | Lowest edge of the window divided by the height of the page, at its deepest in a view. A visit counts with its deepest view of the page. The first screen counts, so a page that fits the window is seen to 100% |
| Reached | Visits at or beyond that depth. The median is `percentile_cont` |
| Width | Wide from 1024 pixels, medium from 600, narrow below |
| Spot | A hundredth of the page's width by a thousandth of its height, so clicks on windows of other widths are scaled |

## Boards and the dashboard

A part shows the numbers of the report it belongs to, with the definitions above: key figures and charts as in the overview, campaigns as in the
breakdown by one field, goals and funnels as saved. The range and comparison of the board apply to every part except "Here now", which always covers
the last 5 and 30 minutes. "All time" begins for each part with the first event of its own site. Numbers of several sites are never added up.

## Comparison

The previous period covers as many calendar days in the viewer's time zone and ends right before the range. While the range is still running,
both periods end at the same moment: today until 14:20 is compared with yesterday until 14:20. "Year before" moves both ends back one year and compares the same calendar days: February 28 with February 28, also around a leap year.

## What changed, alerts and email reports

How a movement is explained, when an alert fires and what an email report covers is defined in [metrics-signals.md](metrics-signals.md).

## Plan and usage

| Metric | Definition |
|---|---|
| Events this month | Events stored in this calendar month in UTC, over all sites, links and pixels of the workspace, of every kind. By the moment of storing, once per event id. Erasing does not lower it |
| Forecast | Events until yesterday, plus today at the larger of its count and the daily average, plus the average for every day left. The average is over the last 7 finished days, or over all if counting began later. None before the first finished day |
| Level | Near from 80% of the plan, reached from 100%, refused from the plan plus its reserve |
| Events a minute | Of a collector: stored within the last 60 seconds |

Reports have no numbers from before the day on which the data of a site begins (ADR-0017); a visit across that day is counted from what is left.
