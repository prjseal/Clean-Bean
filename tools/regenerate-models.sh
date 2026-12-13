#!/usr/bin/env bash
# Regenerates the strongly typed models in template/CleanBean.Models from the
# dev site's document types. Run it after changing a document type, element
# type or data type, then build and commit the changed *.generated.cs files.
#
# Usage: tools/regenerate-models.sh
# Starts the dev site if it is not already running, and stops it again if so.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
HTTP_PORT=39191
HTTPS_PORT=44391
CLIENT_ID="umbraco-back-office-cleanbean-api-user"
CLIENT_SECRET="YlxctrplabjUvE91"
BASE="https://localhost:$HTTPS_PORT"

STARTED=0
if ! lsof -ti "tcp:$HTTP_PORT" -sTCP:LISTEN >/dev/null 2>&1; then
  mkdir -p "$ROOT/.artifacts"
  "$ROOT/tools/start-site.sh" "$ROOT/template/CleanBean.Site" "$HTTP_PORT" "$HTTPS_PORT" "$ROOT/.artifacts/models-site.log" >/dev/null
  STARTED=1
fi
stop_site() {
  if [ "$STARTED" = "1" ]; then
    local pids
    pids="$(lsof -ti "tcp:$HTTP_PORT" -sTCP:LISTEN 2>/dev/null || true)"
    if [ -n "$pids" ]; then kill $pids 2>/dev/null || true; fi
  fi
}
trap stop_site EXIT

TOKEN=""
for _ in $(seq 1 30); do
  TOKEN="$(curl -sk -X POST "$BASE/umbraco/management/api/v1/security/back-office/token" \
    --data-urlencode "grant_type=client_credentials" \
    --data-urlencode "client_id=$CLIENT_ID" \
    --data-urlencode "client_secret=$CLIENT_SECRET" \
    | sed -n 's/.*"access_token" *: *"\([^"]*\)".*/\1/p')"
  [ -n "$TOKEN" ] && break
  sleep 2
done
if [ -z "$TOKEN" ]; then echo "Could not get an access token for $CLIENT_ID." >&2; exit 1; fi

STATUS="$(curl -sk -o /dev/null -w '%{http_code}' -X POST -H "Authorization: Bearer $TOKEN" "$BASE/umbraco/management/api/v1/models-builder/build")"
if [ "$STATUS" != "200" ]; then echo "The models build answered $STATUS." >&2; exit 1; fi

echo "Models regenerated in template/CleanBean.Models. Changed files:"
git -C "$ROOT" status --short template/CleanBean.Models | sed 's/^/  /'
