#!/usr/bin/env bash
# Tests the template install path: installs the dotnet new template from
# .artifacts/nuget, makes a solution under a different name, builds it, runs it
# and checks that the starter kit's pages come up from its uSync files.
#
# Usage: tools/test-template-install.sh [name] [--acceptance] [--keep]
#   name          the project name to create (default MyCafe). Anything but
#                 CleanBean, so a missed rename shows up.
#   --acceptance  run the Playwright suite against the site.
#                 Needs acceptance/mail-sink.js running.
#   --keep        leave the site running (stop it by its port).
# Run tools/build-packages.sh first.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
FEED="$ROOT/.artifacts/nuget"
WORK="${WORK_DIR:-$ROOT/.artifacts/template-install}"
HTTP_PORT="${HTTP_PORT:-39391}"
HTTPS_PORT="${HTTPS_PORT:-44591}"
NAME="MyCafe"; ACCEPTANCE=0; KEEP=0
for arg in "$@"; do
  case "$arg" in
    --acceptance) ACCEPTANCE=1 ;;
    --keep) KEEP=1 ;;
    *) NAME="$arg" ;;
  esac
done

PACKAGE="$(ls "$FEED"/Umbraco.Community.Templates.CleanBean.*.nupkg 2>/dev/null | head -n 1 || true)"
if [ -z "$PACKAGE" ]; then echo "No template package in $FEED. Run tools/build-packages.sh first." >&2; exit 1; fi

stop_site() {
  local pids
  pids="$(lsof -ti "tcp:$HTTP_PORT" -sTCP:LISTEN 2>/dev/null || true)"
  if [ -n "$pids" ]; then kill $pids 2>/dev/null || true; sleep 2; fi
}

echo "== Template install as $NAME ($(basename "$PACKAGE")) =="
stop_site
rm -rf "$WORK"; mkdir -p "$WORK"; cd "$WORK"
dotnet new uninstall Umbraco.Community.Templates.CleanBean >/dev/null 2>&1 || true
dotnet new install "$PACKAGE" --force >/dev/null
dotnet new umbraco-starter-cleanbean -n "$NAME" >/dev/null
cd "$WORK/$NAME"

FAILED=0
# Nothing outside the copied-as-is folders may still carry the kit's own project name.
LEFT="$(grep -rIl "CleanBean" . --exclude-dir=uSync --exclude-dir=wwwroot --exclude-dir=bin --exclude-dir=obj || true)"
NAMES="$(find . -name "*CleanBean*" -not -path "*/wwwroot/*" -not -path "*/uSync/*" || true)"
if [ -n "$LEFT$NAMES" ]; then echo "  FAIL 'CleanBean' is still in:"; echo "$LEFT$NAMES" | sed 's/^/       /'; FAILED=1; else echo "  ok   no file or folder still says CleanBean"; fi

dotnet build "$NAME.Template.sln" --nologo -v quiet > "$WORK/build.log" 2>&1 || { tail -n 30 "$WORK/build.log"; exit 1; }
echo "  ok   $NAME.Template.sln builds"

START="$(date +%s)"
DOTNET_RUN_ARGS="--no-build" "$ROOT/tools/start-site.sh" "$WORK/$NAME/$NAME.Site" "$HTTP_PORT" "$HTTPS_PORT" "$WORK/site.log" >/dev/null
echo "  site answered after $(( $(date +%s) - START ))s"
"$ROOT/tools/check-site.sh" "$HTTP_PORT" || FAILED=1
echo "  log: $(grep -c "ERR\]" "$WORK/site.log" || true) error lines, $(grep -c "database is locked" "$WORK/site.log" || true) mentions of 'database is locked'"

if [ "$ACCEPTANCE" = "1" ] && [ "$FAILED" = "0" ]; then
  echo "== Acceptance suite =="
  (cd "$ROOT/acceptance" && RECORD=1 EVIDENCE_DIR="$ROOT/.artifacts/acceptance-template" BASE_URL="http://localhost:$HTTP_PORT" BACKOFFICE_URL="https://localhost:$HTTPS_PORT" npx playwright test) || FAILED=1
  echo "  videos, screenshots and report: .artifacts/acceptance-template/"
fi

if [ "$KEEP" = "0" ]; then stop_site; fi
if [ "$FAILED" != "0" ]; then echo "TEMPLATE INSTALL TEST FAILED"; exit 1; fi
echo "Template install test passed."
