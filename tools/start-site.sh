#!/usr/bin/env bash
# Starts an Umbraco site in the background for the tests, and waits until it
# answers. Email goes to acceptance/mail-sink.js (SMTP on port 2525), the
# contact form has somewhere to send to, and the form rate limits are raised
# so test runs can go back to back.
#
# Usage: tools/start-site.sh <project folder> <http port> <https port> [log file]
# Prints the process id on the last line. Stop the site with: kill <pid>
set -euo pipefail

PROJECT_DIR="${1:?project folder}"
HTTP_PORT="${2:?http port}"
HTTPS_PORT="${3:?https port}"
LOG_FILE="${4:-$PROJECT_DIR/site.log}"

export ASPNETCORE_ENVIRONMENT=Development
export ASPNETCORE_URLS="https://localhost:$HTTPS_PORT;http://localhost:$HTTP_PORT"
export Umbraco__CMS__WebRouting__UmbracoApplicationUrl="https://localhost:$HTTPS_PORT"
export Umbraco__CMS__Security__BackOfficeHost="https://localhost:$HTTPS_PORT"
export Umbraco__CMS__Global__Smtp__From="noreply@example.com"
export Umbraco__CMS__Global__Smtp__Host="localhost"
export Umbraco__CMS__Global__Smtp__Port="${SMTP_PORT:-2525}"
export Umbraco__CMS__Global__Smtp__SecureSocketOptions="None"
export Cafe__ContactForm__To="cafe@example.com"
export Cafe__RateLimits__AuthFormsPerMinute=60
export Cafe__RateLimits__ContactFormPerMinute=60

cd "$PROJECT_DIR"
nohup dotnet run --no-launch-profile ${DOTNET_RUN_ARGS:-} > "$LOG_FILE" 2>&1 &
PID=$!

# A fresh install imports the whole site on first boot, so allow ten minutes.
for _ in $(seq 1 300); do
  if ! kill -0 "$PID" 2>/dev/null; then
    echo "The site stopped while starting. Last lines of $LOG_FILE:" >&2
    tail -n 40 "$LOG_FILE" >&2
    exit 1
  fi
  STATUS="$(curl -s -m 10 -o /dev/null -w '%{http_code}' "http://localhost:$HTTP_PORT/" || true)"
  # Anything but 200 once the site is answering means it started wrong
  # (a 404 for the home page, say). Give it a minute, then stop waiting.
  if [ "$STATUS" != "200" ] && [ "$STATUS" != "000" ]; then ANSWERED=$(( ${ANSWERED:-0} + 1 )); fi
  if [ "${ANSWERED:-0}" -ge 30 ]; then
    echo "The site answers, but / gives $STATUS and not 200. Last lines of $LOG_FILE:" >&2
    tail -n 20 "$LOG_FILE" >&2
    kill "$PID" 2>/dev/null || true
    exit 1
  fi
  if [ "$STATUS" = "200" ]; then
    echo "Site is up on http://localhost:$HTTP_PORT (log: $LOG_FILE)"
    echo "$PID"
    exit 0
  fi
  sleep 2
done

echo "The site did not answer with 200 within ten minutes. Last lines of $LOG_FILE:" >&2
tail -n 40 "$LOG_FILE" >&2
kill "$PID" 2>/dev/null || true
exit 1
