#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

web_port="${TEST_PORT:-5190}"
collector_port=$((web_port + 1))
database_port=$((web_port + 2))
name="visibeam-browser-tests-$web_port"
log="$(mktemp -d)"

stop() {
  kill $(jobs -p) 2> /dev/null || true
  docker rm -fv "$name" > /dev/null 2>&1 || true
  rm -rf "$log"
}
trap stop EXIT

docker rm -fv "$name" > /dev/null 2>&1 || true
docker run -d --name "$name" -e POSTGRES_DB=visibeam -e POSTGRES_PASSWORD=test-owner -p "127.0.0.1:$database_port:5432" postgres:17 > /dev/null
until docker exec "$name" pg_isready -h 127.0.0.1 -U postgres -d visibeam > /dev/null 2>&1; do perl -e 'select undef, undef, undef, 0.3'; done

export ASPNETCORE_ENVIRONMENT=Development
export Database__OwnerConnection="Host=localhost;Port=$database_port;Database=visibeam;Username=postgres;Password=test-owner"
export Database__WebConnection="Host=localhost;Port=$database_port;Database=visibeam;Username=visibeam_web;Password=test-web"
export Database__CollectorConnection="Host=localhost;Port=$database_port;Database=visibeam;Username=visibeam_collector;Password=test-collector"
export Collection__Secret="secret-for-browser-tests-only-0123456789"
export Collection__SpoolDirectory="$log/spool" Collection__AcceptServerSideFields=true
export Collector__PublicUrl="http://localhost:$collector_port"
export Mail__Folder="$log/mail" Mail__PublicUrl="http://localhost:$web_port"
export Billing__Provider=local
export Plans__Standard=open Plans__Offered__open__Names__en=Open Plans__Offered__open__Features__0=WhiteLabel
export Plans__Offered__small__Names__en=Small Plans__Offered__small__Price="9 EUR a month" Plans__Offered__small__MonthlyEvents=20
export Plans__Offered__small__GraceEvents=5 Plans__Offered__small__Sites=2 Plans__Offered__small__Members=3 Plans__Offered__small__KeptDays=365
export Plans__Offered__small__WhenPastDue=NoAccess Plans__Offered__small__PastDueDays=0

dotnet build Visibeam.slnx -c Release -nologo -v quiet
dotnet run --project src/Visibeam.Web -c Release --no-build --no-launch-profile --urls "http://localhost:$web_port" > "$log/web.log" 2>&1 &
until curl -sf "http://localhost:$web_port/health/ready" > /dev/null; do perl -e 'select undef, undef, undef, 0.3'; done
dotnet run --project src/Visibeam.Collector -c Release --no-build --no-launch-profile --urls "http://localhost:$collector_port" > "$log/collector.log" 2>&1 &
until curl -s "http://localhost:$collector_port/health/live" > /dev/null; do perl -e 'select undef, undef, undef, 0.3'; done

SETUP_CODE="$(sed -nE 's/.*one-time code: ([A-Z0-9]+).*/\1/p' "$log/web.log" | tail -1)"
export SETUP_CODE BASE_URL="http://localhost:$web_port" COLLECTOR_URL="http://localhost:$collector_port"
(cd clients/typescript && npm ci --silent --no-audit --no-fund && npx tsc --noEmit)
(cd tests/browser && npm ci --silent --no-audit --no-fund && npx playwright test --config dashboard.config.ts)

if grep -qE "^(fail|crit):" "$log/web.log" "$log/collector.log"; then
  echo "The hosts logged errors:"
  grep -A14 -hE "^(fail|crit):" "$log/web.log" "$log/collector.log" | head -40
  exit 1
fi
