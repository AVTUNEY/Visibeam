#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -f .local/reference.env ]; then
  set -a
  . .local/reference.env
  set +a
fi
reference="${REFERENCE_SOURCE:-missing}/src/app"
if [ ! -d "$reference" ]; then
  echo "Docs check skipped: $reference not found."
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

capability_pages='^(S|B|G|W)'
referenced="$(grep -hE '^\| `' docs/parity/pages.md docs/parity/endpoints.md | awk -F'|' '{print $3}')"
expanded="$(sed -E 's/S1 to S13/S1 S2 S3 S4 S5 S6 S7 S8 S9 S10 S11 S12 S13/; s/S5 to S11/S5 S6 S7 S8 S9 S10 S11/' <<< "$referenced" | grep -oE '[A-Z][0-9]+' | sort -u)"
without_a_page="B17 G2 G14 W18 W20"
while IFS= read -r id; do
  if ! grep -qx "$id" <<< "$expanded" && ! grep -qw "$id" <<< "$without_a_page"; then
    echo "ROW WITHOUT A PAGE OR ENDPOINT: $id"
    fail=1
  fi
done < <(grep -E "$capability_pages" <<< "$known")

while IFS= read -r package; do
  if ! grep -qi "^| $package |" docs/dependencies.md; then
    echo "NOT IN docs/dependencies.md: $package"
    fail=1
  fi
done < <(grep -oE 'PackageVersion Include="[^"]+"' Directory.Packages.props | cut -d'"' -f2)

[ "$fail" -eq 0 ] || { echo "Docs check failed."; exit 1; }
echo "Docs check passed."
