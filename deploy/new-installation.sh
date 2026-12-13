#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

if [ $# -ne 2 ]; then
  echo "Usage: deploy/new-installation.sh <dashboard domain> <collector domain>" >&2
  exit 2
fi

if [ -e .env ]; then
  echo "deploy/.env exists already. Its secrets belong to the data of this installation, so it is left alone." >&2
  exit 1
fi

secret() { head -c 48 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 40; }

umask 077
cat > .env <<SETTINGS
DASHBOARD_DOMAIN=$1
COLLECTOR_DOMAIN=$2
OWNER_PASSWORD=$(secret)
WEB_PASSWORD=$(secret)
COLLECTOR_PASSWORD=$(secret)
COLLECTION_SECRET=$(secret)
PROTECTION_SECRET=$(secret)
SETTINGS
mkdir -p geo
echo "Wrote deploy/.env. Keep a copy somewhere safe, apart from the backups of the database."
