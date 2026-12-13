#!/usr/bin/env bash
# Tests the package install path: makes a brand new Umbraco site with
# "dotnet new umbraco", adds the CleanBean package from .artifacts/nuget, runs
# it and checks that the starter kit's pages come up.
#
# Usage: tools/test-package-install.sh [runs] [--acceptance] [--keep]
#   runs          how many fresh installs to do, one after another (default 1).
#                 Several in a row catches first-boot SQLite lock races.
#   --acceptance  run the Playwright suite against the last install.
#                 Needs acceptance/mail-sink.js running.
#   --keep        leave the last site running (stop it by its port).
# Run tools/build-packages.sh first. Needs the Umbraco project template:
#   dotnet new install Umbraco.Templates::<the Umbraco version>
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
FEED="$ROOT/.artifacts/nuget"
WORK="${WORK_DIR:-$ROOT/.artifacts/package-install}"
HTTP_PORT="${HTTP_PORT:-39291}"
HTTPS_PORT="${HTTPS_PORT:-44491}"
RUNS=1; ACCEPTANCE=0; KEEP=0
for arg in "$@"; do
  case "$arg" in
    --acceptance) ACCEPTANCE=1 ;;
    --keep) KEEP=1 ;;
    *) RUNS="$arg" ;;
  esac
done

PACKAGE="$(ls "$FEED"/CleanBean.[0-9]*.nupkg 2>/dev/null | head -n 1 || true)"
if [ -z "$PACKAGE" ]; then echo "No CleanBean package in $FEED. Run tools/build-packages.sh first." >&2; exit 1; fi
VERSION="$(basename "$PACKAGE" .nupkg)"; VERSION="${VERSION#CleanBean.}"

stop_site() {
  local pids
  pids="$(lsof -ti "tcp:$HTTP_PORT" -sTCP:LISTEN 2>/dev/null || true)"
  if [ -n "$pids" ]; then kill $pids 2>/dev/null || true; sleep 2; fi
}

check() { # check <path> <text the page must contain>
  local body status
  body="$(curl -s -w '\n%{http_code}' "http://localhost:$HTTP_PORT$1")"
  status="${body##*$'\n'}"
  if [ "$status" != "200" ]; then echo "  FAIL $1 answered $status"; return 1; fi
  if [ -n "${2:-}" ] && ! grep -q "$2" <<<"$body"; then echo "  FAIL $1 does not contain \"$2\""; return 1; fi
  echo "  ok   $1"
}

FAILED=0
for run in $(seq 1 "$RUNS"); do
  echo "== Package install $run of $RUNS (CleanBean $VERSION) =="
  stop_site
  # The feed is rebuilt under the same version number, so drop NuGet's cached copies.
  rm -rf "$HOME"/.nuget/packages/cleanbean "$HOME"/.nuget/packages/cleanbean.{core,membership,backoffice,headless}
  rm -rf "$WORK"; mkdir -p "$WORK"; cd "$WORK"

  cat > nuget.config <<XML
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$FEED" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
XML

  dotnet new umbraco --force -n TestSite --friendly-name "Administrator" --email "admin@example.com" \
    --password "1234567890" --development-database-type SQLite >/dev/null
  dotnet add TestSite/TestSite.csproj package CleanBean --version "$VERSION" >/dev/null
  dotnet build TestSite/TestSite.csproj --nologo -v quiet > build.log 2>&1 || { tail -n 30 build.log; exit 1; }

  START="$(date +%s)"
  DOTNET_RUN_ARGS="--no-build" "$ROOT/tools/start-site.sh" "$WORK/TestSite" "$HTTP_PORT" "$HTTPS_PORT" "$WORK/site.log" >/dev/null
  echo "  site answered after $(( $(date +%s) - START ))s"

  RUN_FAILED=0
  check "/" "Clean Bean" || RUN_FAILED=1
  check "/menu/" "Espresso" || RUN_FAILED=1
  check "/about/" "" || RUN_FAILED=1
  check "/contact/" "Send" || RUN_FAILED=1
  check "/gallery/" "" || RUN_FAILED=1
  check "/search/?q=coffee" "" || RUN_FAILED=1
  check "/register/" "" || RUN_FAILED=1
  check "/dashboard/" "Log in" || RUN_FAILED=1
  check "/clean-bean/style.css" "" || RUN_FAILED=1
  check "/App_Plugins/CafeInbox/umbraco-package.json" "Cafe.Section" || RUN_FAILED=1
  check "/api/v1/menu/getMenu" "Espresso" || RUN_FAILED=1
  STATUS="$(curl -s -o /dev/null -w '%{http_code}' "http://localhost:$HTTP_PORT/no-such-page/")"
  if [ "$STATUS" = "404" ]; then echo "  ok   /no-such-page/ is a 404"; else echo "  FAIL /no-such-page/ answered $STATUS"; RUN_FAILED=1; fi

  LOCKS="$(grep -c "database is locked" "$WORK/site.log" || true)"
  ERRORS="$(grep -c "\] \[*ERR\|ERR\]" "$WORK/site.log" || true)"
  echo "  log: $ERRORS error lines, $LOCKS mentions of 'database is locked'"
  if [ "$RUN_FAILED" != "0" ]; then FAILED=1; cp "$WORK/site.log" "$ROOT/.artifacts/package-install-failed-$run.log"; fi
done

if [ "$ACCEPTANCE" = "1" ] && [ "$FAILED" = "0" ]; then
  echo "== Acceptance suite against the last install =="
  (cd "$ROOT/acceptance" && BASE_URL="http://localhost:$HTTP_PORT" BACKOFFICE_URL="https://localhost:$HTTPS_PORT" npx playwright test) || FAILED=1
fi

if [ "$KEEP" = "0" ]; then stop_site; fi
if [ "$FAILED" != "0" ]; then echo "PACKAGE INSTALL TEST FAILED"; exit 1; fi
echo "Package install test passed ($RUNS of $RUNS)."
