# Visibeam.Conformance

**Purpose.** Differential harness. The same events go to the reference, version 3.5.1, and to Visibeam through their collection endpoints, the same reports are
read from both, and every number is compared as a named fact. `HarnessSelfTests` compares the reference with a second copy of itself and must
always report zero differences.

**Depends on.** All server libraries, `Visibeam.Collector`, `Visibeam.Testing`. Docker.

## Running

```bash
scripts/build-reference-image.sh
dotnet test --project tests/Visibeam.Conformance -c Release
dotnet test --project tests/Visibeam.Conformance -c Release -- --filter-trait "Category=HarnessSelfTest"
```

The script copies the source to a temporary folder, builds the image `visibeam-reference:3.5.1` once and deletes the copy. `--force` rebuilds.
Without the image the tests fail and name the script.

| Variable | Meaning |
|---|---|
| `CONFORMANCE_CASES=visits/,lists/paths` | Only cases whose name starts like this |
| `CONFORMANCE_DUMP=/tmp/facts` | Writes all facts of every case and product to this folder |

## Parts

| Folder | Holds |
|---|---|
| `Scenarios` | Case files, the clock, generated traffic, and what they resolve to: events and report requests |
| `Products` | `ReferenceProduct` (container, REST API), `VisibeamProduct` (real collector host in-process, then the `Analytics` queries with a `TenantSession`) |
| `Comparing` | `FactSet`, `FactComparer`, name and bucket rules |
| `Running` | Sends a case to a product and reads its reports |
| `cases/<area>/` | One scenario per file |
| `rules/names.yml` | Reference names to ours: browsers, systems, devices, channels. One to one, so two rows can never merge |
| `rules/api.yml` | Reference parameter names, operators, and bucket formats |
| `fixtures/` | User agents by name, pools for generated traffic, MaxMind's test database |

One PostgreSQL container holds a database for the reference, one for its twin and ours. Every case gets its own site in each product and runs
once; both test classes read the same run.

## Case files

| Field | Meaning |
|---|---|
| `visitors` | Name to `ip`, `agent` (a name from `fixtures/agents.yml`), `screen`, `language` |
| `events` | In sending order. `at` is a time, `now-3m` or `hour-2h`; `after` counts from the event before. `name` makes a custom event, `identify: true` an identify call, `identity` is sent with any event, `sends` repeats the delivery, `ip`, `host`, `screen`, `language` override |
| `traffic` | Instead of events: seeded random visits, each inside one clock hour, so visit rules do not matter |
| `reports` | `days: a..b` in `zone`, or `from` and `until`; `unit`, `compare`, `filters`, and `show`: `headline`, `series`, `activity`, `trend`, `lists`, `events` or names of single lists; `events` also takes `event` (a name) and `properties` such as `number.price`; `full.<list>` gives all headline numbers per value, and `breakdown: [Path, Browser]` those of combinations; `segment: true` saves the filters as a segment first; `cohort` has `days`, `page` or `event`, and `filters`. Only when named: `sessions` (with `find` to search), `weekly`, `realtime`, `campaigns`, `revenue` (with `currency`), `attribution` (with `event` or `page` as the goal, always for both models); also `retention`, and `behaviour` for what `goal`, `funnel` (`window`, `strict`, `steps`) and `journey` (`steps`, `start`, `end`) describe, with `by` for the split |
| `kind` | `Link` or `Pixel`: every event is a live `GET` of its address at the moment of the test, `at` is ignored and only the query of `url` counts |
| `carryToken` | See below |
| `expected` | Facts worked out by hand from the events and `docs/metrics.md`. Required in every case |
| `deviations` | Id of the row in `docs/DEVIATIONS.md` and the facts that differ |

A fact that a product must not report is pinned as `<missing>`. A fact is `<report>/<name>`, for example `day/pages[/pricing]` or `day/series.views[2026-03-10 10:00]`. `event[3]: Ignored` or `Refused` appears
when a product does not accept an event. Empty buckets are left out, because the reference does not return them. The second bucket with
the same label gets ` #2`.

A deviation fails the test if the fact is not pinned under `expected`, if both products agree after all, or if any other fact differs.

## The token of the reference

The reference answers every event with a token that an open page sends with the next one. It keeps the visit and lets a session survive an
identify call. A page load or a server-side client has no token. Both exist, so a case chooses: `carryToken: false` is the default, because
events with explicit times are what server-side clients send; `carryToken: true` is one page that stays open, and `newPage: true` on an event
drops the token. Our client holds no token, so for us both are the same traffic.

With explicit times the reference never ends a visit while the token is carried, and without it ends the visit at the clock hour. Its third
rule, 30 minutes from the visit's start by its own clock, applies only to live events and cannot be reached here.

## Recordings

An event can carry `recorded`: clicks, scroll depths and seconds of a replay. They go to the reference through its recorder address and to ours through
the store, with the time of the event. Section `recording` compares heatmaps of the range and the lengths of all replays, because the reference selects replays by
the moment they arrived. Clicks lie on corners of our grid of spots.

## Invariants

- A difference is worked out by hand. If we are wrong, the product is fixed with a test; if not, it is declared and pinned.
- Rules translate names only. Numbers are never rounded, masked or merged, and a name that is missing from the rules shows up as a difference.
- The reference runs with a fixed secret and without telemetry and update checks. Its source folder is only read.

**Not covered.** Events sent at the same second in one visit (the reference picks its entry page at random), the search box and paging of lists,
comparison series.
