#!/usr/bin/env bash
# Quick checks that a running site is the Clean Bean starter kit and is whole:
# the main pages, the assets, the Café section's files, the headless API and
# the 404 page. Used by both install tests.
#
# Usage: tools/check-site.sh <http port>
set -uo pipefail
PORT="${1:?http port}"
FAILED=0

check() { # check <path> [text the response must contain]
  local body status
  body="$(curl -s -w '\n%{http_code}' "http://localhost:$PORT$1")"
  status="${body##*$'\n'}"
  if [ "$status" != "200" ]; then echo "  FAIL $1 answered $status"; FAILED=1; return; fi
  if [ -n "${2:-}" ] && ! grep -q "$2" <<<"$body"; then echo "  FAIL $1 does not contain \"$2\""; FAILED=1; return; fi
  echo "  ok   $1"
}

check "/" "Clean Bean"
check "/menu/" "Espresso"
check "/about/"
check "/contact/" "Send"
check "/gallery/"
check "/search/?q=coffee"
check "/register/"
check "/dashboard/" "Log in"
check "/clean-bean/style.css"
check "/App_Plugins/CafeInbox/umbraco-package.json" "Cafe.Section"
check "/api/v1/menu/getMenu" "Espresso"
STATUS="$(curl -s -o /dev/null -w '%{http_code}' "http://localhost:$PORT/no-such-page/")"
if [ "$STATUS" = "404" ]; then echo "  ok   /no-such-page/ is a 404"; else echo "  FAIL /no-such-page/ answered $STATUS"; FAILED=1; fi
exit "$FAILED"
