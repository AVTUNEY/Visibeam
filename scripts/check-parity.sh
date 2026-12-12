#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

reference="${REFERENCE_SOURCE:-../reference-source}/src/app"
if [ ! -d "$reference" ]; then
  echo "Parity check skipped: $reference not found."
  exit 0
fi

fail=0

check_map() {
  local pattern="$1" map="$2" file
  while IFS= read -r file; do
    if ! grep -qF "| \`$file\` |" "docs/parity/$map"; then
      echo "NOT IN docs/parity/$map: $file"
      fail=1
    fi
  done < <(cd "$reference" && find . -name "$pattern" | sed 's#^\./##' | sort)
}

check_map page.tsx pages.md
check_map route.ts endpoints.md

known="$(grep -hoE '^\| [A-Z][0-9]+ \|' docs/parity/*.md | tr -d '| ' | sort -u)"
while IFS= read -r id; do
  if ! grep -qx "$id" <<< "$known"; then
    echo "UNKNOWN ROW REFERENCED: $id"
    fail=1
  fi
done < <(grep -hE '^\| `' docs/parity/pages.md docs/parity/endpoints.md | awk -F'|' '{print $3}' | grep -oE '[A-Z][0-9]+' | sort -u)

[ "$fail" -eq 0 ] || { echo "Parity check failed."; exit 1; }
echo "Parity check passed."
