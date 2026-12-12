# Load tests

`Visibeam.Load` measures a running system. Results and the machine they come from are in `docs/performance.md`.

## Collector

```
dotnet run --project tests/load/Visibeam.Load -c Release -- collect \
  --url http://127.0.0.1:5181/api/collect --sites <id>,<id> --rates 2000,4000 --seconds 120
```

- **Open loop.** Requests leave at the planned rate whether or not earlier ones were answered, and latency counts from the planned
  moment. A slow collector therefore shows up as latency, not as a lower rate. The sender wakes every millisecond, so up to one
  millisecond of each latency is its own.
- One event per request, as from a browser. 8,000 visitors are active at a time, with one to eleven events each, 12% of them custom events
  with two properties. The first site gets half of the traffic, the rest is spread over all sites.
- Each rate runs for `--warm-up` seconds (10) before it is measured. Anything but a 200 within ten seconds is a failure.
- The collector has to trust the sender's address as a proxy, which it does for local addresses, because visitors are told apart by
  `X-Forwarded-For`.

To check that nothing is lost, compare the answered requests, including those of the warm-up, with the rows of `events`.

## Overview

```
dotnet run --project tests/load/Visibeam.Load -c Release -- reports --until 2026-12-12T20:00Z --days 30 --runs 30
```

Runs every overview query alone, then whole pages, each query in its own `TenantSession`. "Overview as opened" repeats what
`OverviewLoader` does with the default tabs: activity first, then headline numbers and series with the previous period and seven lists,
all at the same time. "Overview with every list" adds the other tabs. Two runs before each measurement are not counted.

The site is the largest one unless `--sites` names another. `--zone` sets the time zone, `--page /path` adds a filter on a page, and
`--only Pages` limits the run to measurements with that text in their name. The connection strings are `Database__OwnerConnection`, to add and remove a
member without a usable password, and `Database__WebConnection`.
