# Endpoints

Made from [openapi.json](openapi.json) by `scripts/build-api.sh`. Every address starts with `/api/v1/`. The [guide](README.md) explains periods,
filters, paging and errors.

## Alerts

Rules that watch a number, and the alerts they raised.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/alerts` | Alerts that were raised | `days`, `limit` |
| `GET sites/{siteId}/alert-rules` | Alert rules of a site |  |
| `POST sites/{siteId}/alert-rules` | Add an alert rule |  |
| `GET sites/{siteId}/alert-rules/trial` | Try a rule on the last 30 days | `metric`, `event`, `test`, `threshold`, `period` |
| `PUT sites/{siteId}/alert-rules/{ruleId}` | Change an alert rule |  |
| `DELETE sites/{siteId}/alert-rules/{ruleId}` | Delete an alert rule |  |
| `PUT sites/{siteId}/alert-rules/{ruleId}/pause` | Pause or continue an alert rule |  |

## Boards

Boards of a workspace, and the dashboard of the person of the key.

| Address | What it does | Own parameters |
|---|---|---|
| `GET workspaces/{workspaceId}/boards` | Boards of a workspace |  |
| `POST workspaces/{workspaceId}/boards` | Add a board |  |
| `GET workspaces/{workspaceId}/boards/{boardId}` | One board |  |
| `PUT workspaces/{workspaceId}/boards/{boardId}` | Change a board |  |
| `DELETE workspaces/{workspaceId}/boards/{boardId}` | Delete a board |  |
| `POST workspaces/{workspaceId}/boards/{boardId}/copy` | Copy a board |  |
| `GET workspaces/{workspaceId}/dashboard` | Your own dashboard |  |
| `PUT workspaces/{workspaceId}/dashboard` | Change your own dashboard |  |

## Cohorts

Saved groups of visitors who did something in a period.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/cohorts` | Cohorts of a site |  |
| `POST sites/{siteId}/cohorts` | Add a cohort |  |
| `GET sites/{siteId}/cohorts/{cohortId}` | One cohort |  |
| `PUT sites/{siteId}/cohorts/{cohortId}` | Change a cohort |  |
| `DELETE sites/{siteId}/cohorts/{cohortId}` | Delete a cohort |  |

## Errors

JavaScript errors, grouped into issues.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/reports/errors` | Errors in total | the usual ones, `issue`, `status`, `release`, `environment`, `q` |
| `GET sites/{siteId}/reports/errors/series` | Errors over time | the usual ones, `unit`, `issue`, `status`, `release`, `environment`, `q` |
| `GET sites/{siteId}/reports/errors/values` | Errors by release, environment, browser or page | the usual ones, `by`, `limit`, `issue`, `status`, `release`, `environment`, `q` |
| `GET sites/{siteId}/reports/errors/issues` | Issues | the usual ones, `status`, `release`, `environment`, `q`, `sort`, `order`, `page`, `limit` |
| `GET sites/{siteId}/reports/errors/occurrences` | Occurrences of errors | the usual ones, `issue`, `page`, `limit` |
| `GET sites/{siteId}/reports/errors/occurrences/{occurrenceId}` | One occurrence | the usual ones |
| `GET sites/{siteId}/issues/{issueId}` | One issue |  |
| `PUT sites/{siteId}/issues/{issueId}/status` | Change the status of an issue |  |

## Events

Custom events and their properties.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/reports/events` | Custom events in total | the usual ones, `event` |
| `GET sites/{siteId}/reports/events/series` | Custom events over time | the usual ones, `event`, `unit` |
| `GET sites/{siteId}/reports/events/names` | Names of custom events | the usual ones, `limit` |
| `GET sites/{siteId}/reports/events/log` | Log of events and views | the usual ones, `event`, `kind`, `search`, `page`, `limit` |
| `GET sites/{siteId}/reports/events/properties` | Properties of events | the usual ones, `event` |
| `GET sites/{siteId}/reports/events/properties/values` | Values of one property of events | the usual ones, `event`, `property`, `limit` |
| `GET sites/{siteId}/reports/events/properties/series` | One property of events over time | the usual ones, `event`, `property`, `value`, `unit` |
| `GET sites/{siteId}/reports/events/properties/rows` | Events with their properties | the usual ones, `event`, `page`, `limit` |

## Funnels

Saved funnels and where visitors leave them.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/funnels` | Funnels of a site |  |
| `POST sites/{siteId}/funnels` | Add a funnel |  |
| `GET sites/{siteId}/funnels/{funnelId}` | One funnel |  |
| `PUT sites/{siteId}/funnels/{funnelId}` | Change a funnel |  |
| `DELETE sites/{siteId}/funnels/{funnelId}` | Delete a funnel |  |
| `GET sites/{siteId}/funnels/{funnelId}/numbers` | Where visitors leave a funnel | the usual ones |
| `GET sites/{siteId}/funnels/{funnelId}/series` | A funnel over time | the usual ones, `unit` |
| `GET sites/{siteId}/funnels/{funnelId}/values` | A funnel by device, browser, system or country | the usual ones, `by` |

## Goals

Saved goals and how often they are reached.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/goals` | Goals of a site |  |
| `POST sites/{siteId}/goals` | Add a goal |  |
| `GET sites/{siteId}/goals/{goalId}` | One goal |  |
| `PUT sites/{siteId}/goals/{goalId}` | Change a goal |  |
| `DELETE sites/{siteId}/goals/{goalId}` | Delete a goal |  |
| `GET sites/{siteId}/goals/{goalId}/numbers` | How often a goal was reached | the usual ones |
| `GET sites/{siteId}/goals/{goalId}/series` | A goal over time | the usual ones, `unit` |
| `GET sites/{siteId}/goals/{goalId}/values` | A goal by device, browser, system or country | the usual ones, `by` |

## Links and pixels

Short links that count clicks, and images that count views.

| Address | What it does | Own parameters |
|---|---|---|
| `GET workspaces/{workspaceId}/links` | Links of a workspace |  |
| `POST workspaces/{workspaceId}/links` | Add a link |  |
| `GET workspaces/{workspaceId}/pixels` | Pixels of a workspace |  |
| `POST workspaces/{workspaceId}/pixels` | Add a pixel |  |
| `PUT sites/{siteId}/link` | Change a link |  |
| `PUT sites/{siteId}/pixel` | Change a pixel |  |

## Notes

Notes on days or moments, shown on charts.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/notes` | Notes in a period |  |
| `POST sites/{siteId}/notes` | Add a note |  |
| `PUT sites/{siteId}/notes/{noteId}` | Change a note |  |
| `DELETE sites/{siteId}/notes/{noteId}` | Delete a note |  |

## Replays and heatmaps

Which visits were recorded, and where visitors click and how far they scroll. Recordings themselves are watched in the dashboard only.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/reports/replays` | Recorded visits | the usual ones, `find`, `length`, `view`, `page`, `limit` |
| `GET sites/{siteId}/reports/heatmaps` | Pages with a heatmap | the usual ones, `show`, `q`, `page`, `limit` |
| `GET sites/{siteId}/reports/heatmaps/clicks` | Where visitors click on a page | the usual ones, `path`, `width` |
| `GET sites/{siteId}/reports/heatmaps/scroll` | How far visitors scroll on a page | the usual ones, `path`, `width` |

## Reports

Traffic, lists, comparison, behaviour and realtime.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/reports/overview` | Headline numbers | the usual ones |
| `GET sites/{siteId}/reports/series` | Visitors and page views over time | the usual ones, `unit` |
| `GET sites/{siteId}/reports/weekly` | Visitors by weekday and hour | the usual ones |
| `GET sites/{siteId}/reports/retention` | Returning visitors | the usual ones |
| `GET sites/{siteId}/reports/explanation` | What changed, and what explains it | the usual ones, `show` |
| `GET sites/{siteId}/reports/breakdown` | All numbers by one to four fields | the usual ones, `by`, `q`, `sort`, `order`, `page`, `limit` |
| `GET sites/{siteId}/reports/campaigns` | Campaigns | the usual ones, `by`, `q`, `sort`, `order`, `page`, `limit` |
| `GET sites/{siteId}/reports/comparison` | Two periods value by value | the usual ones, `by`, `show`, `q`, `sort`, `order`, `page`, `limit` |
| `GET sites/{siteId}/reports/journeys` | Paths through the site | the usual ones, `steps`, `start`, `end` |
| `GET sites/{siteId}/reports/attribution` | Where visitors who reached a goal came from | the usual ones, `goal`, `is`, `model` |
| `GET sites/{siteId}/reports/realtime` | The last thirty minutes | the usual ones |
| `GET sites/{siteId}/reports/lists/{kind}` | One full list with all numbers | the usual ones, `q`, `sort`, `order`, `page`, `limit` |
| `GET sites/{siteId}/reports/values` | Values of a field, for filters | the usual ones, `by`, `q` |

## Revenue

Orders, in one currency at a time.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/reports/revenue` | Revenue in total | the usual ones, `currency`, `event` |
| `GET sites/{siteId}/reports/revenue/series` | Revenue over time | the usual ones, `currency`, `event`, `unit` |
| `GET sites/{siteId}/reports/revenue/events` | Revenue by event | the usual ones, `currency`, `limit` |
| `GET sites/{siteId}/reports/revenue/values` | Revenue by source, place or device | the usual ones, `currency`, `event`, `by`, `limit` |
| `GET sites/{siteId}/reports/revenue/buyers` | Buyers | the usual ones, `currency`, `event`, `q`, `sort`, `order`, `page`, `limit` |

## Schedules

Reports by email.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/schedules` | Reports by email |  |
| `POST sites/{siteId}/schedules` | Add a report by email |  |
| `GET sites/{siteId}/schedules/deliveries` | Reports that were sent | `limit` |
| `PUT sites/{siteId}/schedules/{scheduleId}` | Change a report by email |  |
| `DELETE sites/{siteId}/schedules/{scheduleId}` | Delete a report by email |  |
| `PUT sites/{siteId}/schedules/{scheduleId}/pause` | Pause or continue a report by email |  |
| `POST sites/{siteId}/schedules/{scheduleId}/send` | Send a report now |  |

## Segments

Saved sets of filters.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/segments` | Segments of a site |  |
| `POST sites/{siteId}/segments` | Add a segment |  |
| `GET sites/{siteId}/segments/{segmentId}` | One segment |  |
| `PUT sites/{siteId}/segments/{segmentId}` | Change a segment |  |
| `DELETE sites/{siteId}/segments/{segmentId}` | Delete a segment |  |

## Sessions

Single visitors. A session is one pseudonymous visitor for up to a month.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/reports/sessions/totals` | Sessions in total | the usual ones |
| `GET sites/{siteId}/reports/sessions` | Sessions | the usual ones, `find`, `page`, `limit` |
| `GET sites/{siteId}/reports/sessions/properties` | Properties of visitors | the usual ones |
| `GET sites/{siteId}/reports/sessions/properties/values` | Values of one property of visitors | the usual ones, `property`, `limit` |
| `GET sites/{siteId}/reports/sessions/properties/series` | One property of visitors over time | the usual ones, `property`, `value`, `unit` |
| `GET sites/{siteId}/reports/sessions/properties/rows` | Visitors with their properties | the usual ones, `page`, `limit` |
| `GET sites/{siteId}/sessions/{sessionId}` | One session |  |
| `GET sites/{siteId}/sessions/{sessionId}/events` | Activity of one session | `page`, `limit` |

## Shares

Links that show reports to people without an account. Passwords are set in the dashboard only.

| Address | What it does | Own parameters |
|---|---|---|
| `GET workspaces/{workspaceId}/boards/{boardId}/shares` | Shares of a board |  |
| `POST workspaces/{workspaceId}/boards/{boardId}/shares` | Share a board |  |
| `PUT workspaces/{workspaceId}/boards/{boardId}/shares/{shareId}` | Change a share of a board |  |
| `DELETE workspaces/{workspaceId}/boards/{boardId}/shares/{shareId}` | Delete a share of a board |  |
| `PUT workspaces/{workspaceId}/boards/{boardId}/shares/{shareId}/switch` | Switch a share of a board on or off |  |
| `GET sites/{siteId}/shares` | Shares of a site |  |
| `POST sites/{siteId}/shares` | Share reports of a site |  |
| `PUT sites/{siteId}/shares/{shareId}` | Change a share of a site |  |
| `DELETE sites/{siteId}/shares/{shareId}` | Delete a share of a site |  |
| `PUT sites/{siteId}/shares/{shareId}/switch` | Switch a share of a site on or off |  |

## Sites

Websites, and what is true for every site. Links and pixels are sites of another kind, so all reports work for them too.

| Address | What it does | Own parameters |
|---|---|---|
| `GET workspaces/{workspaceId}/sites` | Websites of a workspace |  |
| `POST workspaces/{workspaceId}/sites` | Add a website |  |
| `GET workspaces/{workspaceId}/sites/visitors` | Visitors of every website, last 7 days |  |
| `GET sites/{siteId}` | One site, link or pixel |  |
| `PUT sites/{siteId}` | Change a website |  |
| `DELETE sites/{siteId}` | Delete a site, link or pixel | `name` |
| `POST sites/{siteId}/reset` | Delete the collected data of a site |  |
| `GET sites/{siteId}/activity` | First and last event, visitors right now |  |

## Vitals

Web vitals: how fast pages load and react.

| Address | What it does | Own parameters |
|---|---|---|
| `GET sites/{siteId}/reports/vitals` | Web vitals in total | the usual ones |
| `GET sites/{siteId}/reports/vitals/series` | One web vital over time | the usual ones, `vital`, `unit` |
| `GET sites/{siteId}/reports/vitals/values` | One web vital by page, device or place | the usual ones, `vital`, `by`, `sort`, `limit` |

## Workspaces

The key and the workspaces it opens.

| Address | What it does | Own parameters |
|---|---|---|
| `GET me` | The key and its workspaces |  |
| `GET workspaces` | Workspaces of the key |  |
| `GET workspaces/{workspaceId}` | One workspace |  |
