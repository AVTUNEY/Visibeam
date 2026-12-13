# Operating Visibeam

For a server with Docker, 2 processor cores, 4 GB of memory and two domain names that point to it. `docs/configuration.md` lists every setting.

## Install

```bash
git clone <this repository> visibeam && cd visibeam
deploy/new-installation.sh stats.your-company.example collect.your-company.example
docker compose -f deploy/compose.yml up --build --detach --wait
docker compose -f deploy/compose.yml logs web | grep "one-time code"
```

Open the first domain, enter the code, and create the owner's account. The first domain shows the dashboard, the second receives events and serves the
tracker. Certificates come from Let's Encrypt by themselves; for that, ports 80 and 443 have to be reachable.

`deploy/.env` holds the secrets of this installation. Keep a copy away from the server:

- Without `PROTECTION_SECRET` nobody's second factor works any more, also with a backup of the database.
- After a change of `COLLECTION_SECRET` every visitor counts as new.

## What runs

| Part | Job | Keeps |
|---|---|---|
| `proxy` | HTTPS, one address per host | Certificates |
| `web` | Dashboard, API, alerts, reports, removal of data. Brings the database up to date when it starts | Nothing |
| `collector` | Receives events and recordings, serves the tracker | Events on disk while the database is away |
| `database` | PostgreSQL 17 | Everything else |

The two hosts run without root, without rights of the kernel, and cannot write outside their volumes. The database is reachable from inside only.

## Update

```bash
deploy/backup.sh ~/visibeam-before-update
git pull
docker compose -f deploy/compose.yml up --build --detach --wait
```

Changes to the database only go forward. To return to an older version, restore the backup taken before. Trackers keep their events and send
them again when the collector is away for a moment.

## Back up and restore

```bash
deploy/backup.sh /somewhere/else/visibeam-$(date +%F)
deploy/restore.sh /somewhere/else/visibeam-2026-12-13
```

A backup contains names and addresses of your people, hashes of passwords and keys, and all statistics. Keep it like the database itself. Restoring
replaces everything; roles and passwords of the database come from `deploy/.env`. On a new server install first, with the old `.env`, then restore.

## Places of visitors

Countries and cities need a database in the MaxMind format. Put it into `deploy/geo`, add `GEO_DATABASE=/geo/<file>` to `deploy/.env`, and start the
collector again. Without it, places stay empty. Addresses of visitors are used to look this up and are never stored.

## Watch

- `/health/live` says that a host runs, `/health/ready` that it can work. The collector answers `Degraded` while it keeps events on disk.
- `docker compose -f deploy/compose.yml logs --since 1h` shows warnings and errors. They never contain events or secrets.
- `OTEL_EXPORTER_OTLP_ENDPOINT` sends metrics and traces to your own collector: queue, batches, spool, refused events, time of queries.
- If the collector reports events it set aside, they are in its volume under `rejected` or `expired`, with the reason in the log.

## Grow

One server carries a few hundred events a second; measured numbers are in `docs/performance.md`. Give PostgreSQL about a quarter of the memory
(`DATABASE_MEMORY` in `deploy/.env`). Further collectors and web hosts can run beside each other: every collector needs a spool of its own, and the
proxy has to keep a browser on the same web host, because the dashboard holds a connection.

## Mail

This version writes letters into a folder and sends nothing. Set `MAIL_FOLDER=/mail` to see them. A mail provider is one more implementation of
`IMailSender` (ADR-0011).

## Remove

`docker compose -f deploy/compose.yml down` stops everything and keeps the data. With `--volumes` the data is gone for good.

## Check the set-up itself

`scripts/test-deploy.sh` starts a separate installation with its own certificates on ports 5480 and 5443, takes the database away while events arrive, makes
a backup, restores it, and removes everything again.
