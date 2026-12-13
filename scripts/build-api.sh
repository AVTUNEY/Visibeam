#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

VISIBEAM_WRITE_API_DOCUMENT=1 dotnet test --project tests/Visibeam.Web.Tests -c Release -- --filter-method "*Document_IsTheOneInTheRepository"
python3 scripts/build-clients.py
