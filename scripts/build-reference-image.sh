#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

image="visibeam-reference:3.5.1"
source="${REFERENCE_SOURCE:-../reference-source}"

if [ "${1:-}" != "--force" ] && docker image inspect "$image" > /dev/null 2>&1; then
  echo "$image exists. Rebuild it with $0 --force."
  exit 0
fi

if [ ! -f "$source/Dockerfile" ]; then
  echo "The reference source is not at $source. Set REFERENCE_SOURCE."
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
