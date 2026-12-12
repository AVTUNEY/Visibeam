#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

image="visibeam-reference:3.5.1"
if [ -f .local/reference.env ]; then
  set -a
  . .local/reference.env
  set +a
fi
source="${REFERENCE_SOURCE:-}"

if [ "${1:-}" != "--force" ] && docker image inspect "$image" > /dev/null 2>&1; then
  echo "$image exists. Rebuild it with $0 --force."
  exit 0
fi

if [ ! -f "$source/Dockerfile" ]; then
  echo "The reference source was not found. Set REFERENCE_SOURCE, or write .local/reference.env."
  exit 1
fi

version="$(sed -nE 's/^  "version": "([^"]+)".*/\1/p' "$source/package.json" | head -1)"
if [ "$image" != "visibeam-reference:$version" ]; then
  echo "The reference source is version $version, the harness expects $image."
  exit 1
fi

scratch="$(mktemp -d "${REFERENCE_SCRATCH:-${TMPDIR:-/tmp}}/reference-XXXXXX")"
trap 'rm -rf "$scratch"' EXIT
cp -R "$source/." "$scratch/"
docker build --build-arg SKIP_BUILD_GEO=1 --tag "$image" "$scratch"
echo "Built $image."
