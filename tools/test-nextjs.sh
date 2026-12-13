#!/usr/bin/env bash
# Proves the headless side: cold boots the dev site with the Next.js
# revalidation hook turned on, builds and starts the Next.js site in nextjs/
# against it, and runs the headless spec of the acceptance suite, filmed.
# Needs acceptance/mail-sink.js running for the contact email check.
#
# Usage: tools/test-nextjs.sh [--keep]
#   --keep  leave both sites running afterwards
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
HTTP_PORT=39191
HTTPS_PORT=44391
NEXT_PORT=3939
KEEP=0
[ "${1:-}" = "--keep" ] && KEEP=1

mkdir -p "$ROOT/.artifacts"
# A secret for this run only. Never a real one, never written to a file.
SECRET="$(openssl rand -hex 24)"

stop_port() { local pid; pid="$(lsof -ti "tcp:$1" -sTCP:LISTEN || true)"; [ -n "$pid" ] && kill $pid || true; }
stop_all() { stop_port "$NEXT_PORT"; stop_port "$HTTP_PORT"; }

stop_all
"$ROOT/tools/reset-site.sh" > /dev/null

echo "== Starting the Umbraco site with the revalidation hook on =="
export NextJs__Revalidate__Enabled=true
export NextJs__Revalidate__WebHookUrls="[\"http://localhost:$NEXT_PORT/api/revalidate\"]"
export NextJs__Revalidate__WebHookSecret="$SECRET"
"$ROOT/tools/start-site.sh" "$ROOT/template/CleanBean.Site" "$HTTP_PORT" "$HTTPS_PORT" "$ROOT/.artifacts/nextjs-umbraco.log" > /dev/null

echo "== Building and starting the Next.js site =="
cd "$ROOT/nextjs"
npm ci --no-audit --no-fund > "$ROOT/.artifacts/nextjs-build.log" 2>&1
npm run build >> "$ROOT/.artifacts/nextjs-build.log" 2>&1
UMBRACO_URL="http://localhost:$HTTP_PORT" NEXTJS_REVALIDATE_WEBHOOK_SECRET="$SECRET" \
  nohup npm run start > "$ROOT/.artifacts/nextjs-site.log" 2>&1 &
for _ in $(seq 1 60); do
  [ "$(curl -s -m 5 -o /dev/null -w '%{http_code}' "http://localhost:$NEXT_PORT/" || true)" = "200" ] && break
  sleep 1
done

FAILED=0
echo "== Headless spec =="
(cd "$ROOT/acceptance" && RECORD=1 EVIDENCE_DIR="$ROOT/.artifacts/acceptance-nextjs" \
  NEXTJS_URL="http://localhost:$NEXT_PORT" BASE_URL="http://localhost:$HTTP_PORT" BACKOFFICE_URL="https://localhost:$HTTPS_PORT" \
  npx playwright test tests/06-headless-nextjs.spec.js) || FAILED=1

SENT="$(grep -c "Sent the Next.js revalidate message" "$ROOT/.artifacts/nextjs-umbraco.log" || true)"
echo "  Umbraco sent $SENT revalidate messages that the Next.js site accepted"

if [ "$KEEP" = "0" ]; then stop_all; fi
if [ "$FAILED" != "0" ]; then echo "NEXT.JS TEST FAILED"; exit 1; fi
echo "Next.js test passed. Videos and screenshots: .artifacts/acceptance-nextjs/"
