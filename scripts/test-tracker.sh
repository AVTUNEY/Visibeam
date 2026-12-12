#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

version="$(node -p "require('./tests/browser/package.json').devDependencies['@playwright/test']")"

(cd src/Visibeam.Tracker && npm ci --silent --no-audit --no-fund && npm run -s build)
if ! git diff --quiet -- src/Visibeam.Collector/Assets/tracker.js; then
  echo "The built tracker differs from the committed one. Commit src/Visibeam.Collector/Assets/tracker.js."
  [ "${ALLOW_UNCOMMITTED:-0}" = "1" ] || exit 1
fi

(cd tests/browser && npm ci --silent --no-audit --no-fund && npx playwright install chromium webkit > /dev/null)
(cd tests/browser && npx playwright test --config tracker.config.ts --project chromium --project webkit)
docker run --rm --ipc=host -v "$PWD:/repo" -w /repo/tests/browser -e HOME=/root \
  "mcr.microsoft.com/playwright:v$version-noble" npx playwright test --config tracker.config.ts --project firefox
