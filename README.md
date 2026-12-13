# Visibeam

Privacy-first web and product analytics. No cookies on visitors, no stored IP addresses, numbers with written definitions.
Visits, events, goals, funnels, revenue, replays, errors and more, for sites, links and pixels.

## Run it

With Docker only:

```bash
docker compose up --build
docker compose logs web | grep "one-time code"
```

With the .NET 10 SDK, and Docker for the database:

```bash
scripts/dev.sh
```

Docker also fills a workspace named Demo with three sites and a year of made-up traffic, which takes about a minute. It appears in the
workspace menu after the set-up page. For `scripts/dev.sh`, see `docs/modules/Visibeam.DataSeeder.md`.

Open http://localhost:5180 and enter the one-time code from the log. Create a site, and place the line of code it shows on a page. The collector
listens on http://localhost:5181. To use your own PostgreSQL 17, set `Database__OwnerConnection`, `Database__WebConnection` and
`Database__CollectorConnection`; the first one needs the right to create roles.

Once after cloning, switch on the push guard: `git config core.hooksPath .githooks`, and list words that must never be published in
`.local/blocked-words`.

To run it for others, with HTTPS and backups, follow `docs/operating.md`.

## Check it

```bash
scripts/check.sh            # build, formatting, rules, all .NET tests and the comparison with the reference (Docker needed)
scripts/check.sh --quick    # the same without Docker
scripts/test-tracker.sh     # the tracker in Chromium, WebKit and Firefox
scripts/test-dashboard.sh   # every page in a browser, with accessibility checks
scripts/test-deploy.sh      # the production set-up: HTTPS, an outage of the database, backup and restore
```

Scripts for browsers need Node 22 or newer.

## Find your way

| | |
|---|---|
| `CLAUDE.md`, `docs/CODING.md` | Engineering rules |
| `docs/PLAN.md` | Milestones and what comes next |
| `docs/operating.md` | Install, update, back up and watch a server |
| `docs/configuration.md` | Every setting of both hosts |
| `docs/metrics.md` | What every number means |
| `docs/adr/` | Why it is built this way |
| `docs/design/README.md` | The design system; live at `/design` in development |
| `docs/parity/`, `docs/DEVIATIONS.md` | Feature inventory, and differences from the reference product |
