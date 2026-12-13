# Performance

Speed work is scheduled for M8. These are the first measurements, taken on 2026-12-13 on an Apple laptop (12 cores, 32 GB) with PostgreSQL 17
in Docker Desktop (7.7 GB for all containers, `shared_buffers` 2 GB), 50 million events on 6 sites, 34 GB. Other programs were running.

| Target | Measured | Met |
|---|---|---|
| Overview queries for 30 days under 500 ms at p95 | Largest site, 4.07 million views in 30 days: most queries about 1 s, pages 2.7 s, series 6.3 s; the whole page 42 s with 11 queries at once | no |
| Collector 2,000 events per second, p99 under 50 ms | Not measured | unknown |

The numbers belong to the variant on the local branch `m1/load`, which reads visit summaries. It was not merged: the plain queries on main were
not timed on this data, so a gain is not shown.

## What is known

One headline query on a site with 265,000 visits in 30 days took 23 s, of which 22.7 s were spent reading 124,000 pages from disk. The rows of one
site are spread among those of all others, and the data is far larger than memory. The count itself took about half a second.

## For M8, untested

- A covering index on the visits or events of a site, so a query reads only neighbouring index pages.
- The summaries on `m1/load`, together with such an index. They passed an equality test against the plain queries on random traffic.
- Fewer queries per page, or fewer at the same time.
- Storing sites apart, for example by hash partitions, so rows of one site lie together.
- The same measurements on Linux with storage like a customer's.

**Required before a site with more than about a million views a month goes live:** the first target, met and measured.

## What the recorder costs a page

Measured on 2026-12-13 with `node recorder-cost.ts` in `tests/browser`: Chromium on the laptop above, a page of 4,500 elements that changes 50 of them
every 100 ms, with moving, scrolling and clicking for 10 seconds. Medians of three rounds.

| Page with | Main thread in 10 s | Of it scripts | Longest task | Sent |
|---|---|---|---|---|
| No tracker | 444 ms | 10 ms | under 50 ms | – |
| Tracker | 433 ms | 15 ms | under 50 ms | one view |
| Heatmap | 491 ms | 17 ms | under 50 ms | 59 KB, nearly all of it the picture of the page, once a week per page and width |
| Replay and heatmap | 639 ms | 144 ms | under 50 ms | 216 KB |

Scripts, gzipped: tracker 2.4 KB on every page, recorder 25.6 KB on recorded visits only, fetched after the first view was answered and started when the page is idle. One round with the processor slowed
down four times: 1.7 s of main thread with the tracker alone and 3.0 s with replay and heatmap, the longest task 84 ms and 142 ms. That task takes the first picture
of the page and grows with the number of its elements.
