#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

work="$(mktemp -d)"
export INSTALLATION=visibeam-deploy-test COMPOSE_ENV_FILES="$work/.env" HTTP_PORT="${TEST_HTTP_PORT:-5480}" HTTPS_PORT="${TEST_HTTPS_PORT:-5443}"
compose() { docker compose -f deploy/compose.yml "$@"; }
stop() {
  compose down --volumes --timeout 5 > /dev/null 2>&1 || true
  rm -rf "$work"
}
trap stop EXIT

cp deploy/new-installation.sh "$work/"
"$work/new-installation.sh" dashboard.localhost collect.localhost > /dev/null
echo "CERTIFICATES=internal" >> "$work/.env"
mkdir -p deploy/geo
docker run --rm -e DASHBOARD_DOMAIN=stats.example -e COLLECTOR_DOMAIN=collect.example -e CERTIFICATE_RULE= \
  -v "$PWD/deploy/Caddyfile:/etc/caddy/Caddyfile:ro" caddy:2 caddy validate --config /etc/caddy/Caddyfile > /dev/null 2>&1
echo "The proxy accepts its configuration with public certificates"
compose up --build --detach --wait --quiet-pull

ask() { curl -sk --max-time 20 --resolve "dashboard.localhost:$HTTPS_PORT:127.0.0.1" --resolve "collect.localhost:$HTTPS_PORT:127.0.0.1" "$@"; }
query() { compose exec -T database psql -U visibeam_owner -d visibeam -qtAc "$1"; }
expect() {
  if [ "$2" != "$3" ]; then
    echo "$1: expected '$2', got '$3'" >&2
    exit 1
  fi
  echo "$1: $3"
}
eventually() {
  for _ in $(seq 1 60); do
    [ "$(query "$2" 2> /dev/null || true)" = "$3" ] && break
    perl -e 'select undef, undef, undef, 1'
  done
  expect "$1" "$3" "$(query "$2")"
}
send() {
  ask -o /dev/null -w '%{http_code}' -H 'User-Agent: Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) Version/18.0 Safari/605.1.15' \
    --json "{\"site\":\"$site\",\"url\":\"https://shop.example/$1\",\"host\":\"shop.example\"}" "https://collect.localhost:$HTTPS_PORT/api/collect"
}

dashboard="https://dashboard.localhost:$HTTPS_PORT"
expect "The set-up page answers over HTTPS" 200 "$(ask -o /dev/null -w '%{http_code}' "$dashboard/setup")"
expect "Browsers are told to stay on HTTPS" 1 "$(ask -D - -o /dev/null "$dashboard/setup" | grep -ci '^strict-transport-security')"
expect "Plain HTTP leads to HTTPS" 308 "$(curl -s -o /dev/null -w '%{http_code}' -H 'Host: dashboard.localhost' "http://127.0.0.1:$HTTP_PORT/setup")"
expect "Pages for developers are absent" 404 "$(ask -o /dev/null -w '%{http_code}' "$dashboard/design")"
expect "The tracker is served" 200 "$(ask -o /dev/null -w '%{http_code}' "https://collect.localhost:$HTTPS_PORT/beam.js")"

site="$(uuidgen | tr 'A-Z' 'a-z')"
workspace="$(uuidgen | tr 'A-Z' 'a-z')"
query "insert into workspaces (id, name, slug, created_at) values ('$workspace', 'Shop', 'shop', now());
  insert into sites (id, workspace_id, name, domain, created_at) values ('$site', '$workspace', 'Shop', 'shop.example', now())"
expect "An event is accepted" 200 "$(send first)"
eventually "It is stored" "select count(*) from events" 1

compose stop database > /dev/null 2>&1
expect "An event is accepted while the database is away" 200 "$(send second)"
compose up --detach --wait database > /dev/null 2>&1
eventually "It is stored afterwards" "select count(*) from events" 2

deploy/backup.sh "$work/backup"
query "delete from events"
deploy/restore.sh "$work/backup" <<< replace > /dev/null 2>&1
compose up --detach --wait > /dev/null 2>&1
eventually "The backup brings the events back" "select count(*) from events" 2
expect "The dashboard works with the restored data" 200 "$(ask -o /dev/null -w '%{http_code}' "$dashboard/health/ready")"
echo "The production set-up works."
