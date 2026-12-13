#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

quick=0
[ "${1:-}" = "--quick" ] && quick=1

step() { printf '\n== %s\n' "$1"; }

step "File sizes"
scripts/check-file-sizes.sh

step "Inventory and dependencies"
scripts/check-docs.sh

step "Clients"
python3 scripts/build-clients.py --check

step "Build"
dotnet build Visibeam.slnx -c Release -warnaserror -nologo -v quiet

step "Formatting"
dotnet format Visibeam.slnx --verify-no-changes --no-restore
echo "Formatting check passed."

if [ "$quick" -eq 0 ]; then
  step "Reference image"
  scripts/build-reference-image.sh
fi

step "Tests"
if [ "$quick" -eq 1 ]; then
  dotnet test --solution Visibeam.slnx -c Release --no-build -- --filter-not-trait "Category=Docker" --ignore-exit-code 8
else
  dotnet test --solution Visibeam.slnx -c Release --no-build -- --ignore-exit-code 8
fi

printf '\nAll checks passed.\n'
