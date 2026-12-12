#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

fail=0

check() {
  local limit="$1" name="$2"
  shift 2
  local folder file lines
  for folder in "$@"; do
    [ -d "$folder" ] || continue
    while IFS= read -r -d '' file; do
      lines=$(wc -l < "$file" | tr -d ' ')
      if [ "$lines" -gt "$limit" ]; then
        echo "TOO LARGE: $file has $lines lines (limit $limit)"
        fail=1
      fi
    done < <(find "$folder" \( -name bin -o -name obj -o -name node_modules -o -name dist -o -name lib \) -prune -o -type f -name "$name" -print0)
  done
}

check 500 '*.cs' src tests tools
check 250 '*.razor' src tests
check 500 '*.css' src
check 500 '*.ts' src tests
check 150 '*.yml' tests
check 300 '*.md' docs .claude

lines=$(wc -l < CLAUDE.md | tr -d ' ')
if [ "$lines" -gt 100 ]; then
  echo "TOO LARGE: CLAUDE.md has $lines lines (limit 100)"
  fail=1
fi

[ "$fail" -eq 0 ] || { echo "File size check failed."; exit 1; }
echo "File size check passed."
