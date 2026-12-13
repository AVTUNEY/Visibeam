#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

source_file="${1:?Usage: deploy/restore.sh <file>}"
docker compose exec -T database pg_restore --list < "$source_file" > /dev/null
read -r -p "This replaces everything in the database of this installation. Type 'replace' to go on: " answer
if [ "$answer" != "replace" ]; then
  echo "Nothing was changed."
  exit 1
fi

docker compose stop web collector
docker compose exec -T database dropdb -U visibeam_owner --force visibeam
docker compose exec -T database createdb -U visibeam_owner visibeam
docker compose exec -T database pg_restore -U visibeam_owner -d visibeam --exit-on-error < "$source_file"
docker compose start web collector
echo "Restored $source_file. Events that the collector kept on disk are added now."
