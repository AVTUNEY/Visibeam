#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

target="${1:?Usage: deploy/backup.sh <file>}"
umask 077
docker compose exec -T database pg_dump -U visibeam_owner -d visibeam --format=custom > "$target.part"
docker compose exec -T database pg_restore --list < "$target.part" > /dev/null
mv "$target.part" "$target"
echo "Wrote $target. It does not contain deploy/.env."
