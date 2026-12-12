#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -z "${Database__OwnerConnection:-}" ]; then
  docker compose up -d --wait database
fi

export ASPNETCORE_ENVIRONMENT=Development
mkdir -p .local
dotnet build src/Visibeam.Web -nologo -v quiet
dotnet build src/Visibeam.Collector -nologo -v quiet

trap 'kill 0' EXIT
dotnet run --project src/Visibeam.Web --no-build --no-launch-profile --urls http://localhost:5180 &
until curl -sf http://localhost:5180/health/ready > /dev/null; do perl -e 'select undef, undef, undef, 0.3'; done
dotnet run --project src/Visibeam.Collector --no-build --no-launch-profile --urls http://localhost:5181 &
until curl -s http://localhost:5181/health/live > /dev/null; do perl -e 'select undef, undef, undef, 0.3'; done
printf '\nDashboard  http://localhost:5180\nCollector  http://localhost:5181\n\n'
wait
