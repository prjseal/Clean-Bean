#!/usr/bin/env bash
# Builds every NuGet package into .artifacts/nuget:
#   CleanBean (the starter kit), CleanBean.Core, CleanBean.Membership,
#   CleanBean.Backoffice, CleanBean.Headless and the dotnet new template.
#
# The starter kit's content travels as package.zip, which only a running site
# can export. So this script cold boots the dev site (a fresh database built
# from uSync/), asks it for the package, stops it, and then packs.
#
# Usage: tools/build-packages.sh [version]
#   version defaults to the <Version> in template/CleanBean/CleanBean.csproj.
# The dev site must be stopped first. Its database is deleted and rebuilt.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SITE="$ROOT/template/CleanBean.Site"
PACKAGE_PROJECT="$ROOT/template/CleanBean"
OUT="$ROOT/.artifacts/nuget"
HTTP_PORT=39191
HTTPS_PORT=44391
CLIENT_ID="umbraco-back-office-cleanbean-api-user"
CLIENT_SECRET="YlxctrplabjUvE91"

VERSION="${1:-$(sed -n 's/.*<Version>\(.*\)<\/Version>.*/\1/p' "$PACKAGE_PROJECT/CleanBean.csproj" | head -n 1)}"
echo "Building packages at version $VERSION"

if lsof -ti "tcp:$HTTP_PORT" -sTCP:LISTEN >/dev/null 2>&1; then
  echo "Something is already listening on port $HTTP_PORT. Stop the dev site first." >&2
  exit 1
fi

stop_site() {
  local pids
  pids="$(lsof -ti "tcp:$HTTP_PORT" -sTCP:LISTEN 2>/dev/null || true)"
  if [ -n "$pids" ]; then kill $pids 2>/dev/null || true; fi
}
trap stop_site EXIT

echo "1/4 Building the solution"
dotnet build "$ROOT/template/CleanBean.sln" -c Release --nologo -v quiet

echo "2/4 Cold booting the dev site"
"$ROOT/tools/reset-site.sh"
mkdir -p "$ROOT/.artifacts"
DOTNET_RUN_ARGS="-c Release --no-build" "$ROOT/tools/start-site.sh" "$SITE" "$HTTP_PORT" "$HTTPS_PORT" "$ROOT/.artifacts/package-export-site.log" >/dev/null

echo "3/4 Exporting package.zip"
# The token endpoint only answers over HTTPS. The dev certificate is self-signed, hence -k.
BASE="https://localhost:$HTTPS_PORT"
TOKEN=""
# The API user is created just after the site starts, so allow it a moment.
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

PACKAGE_ID="$(curl -sk -f -H "Authorization: Bearer $TOKEN" "$BASE/api/v1/package/$VERSION" | tr -d '"')"
if [ -z "$PACKAGE_ID" ]; then echo "The site did not create the package." >&2; exit 1; fi

mkdir -p "$PACKAGE_PROJECT/Migrations"
curl -sk -f -H "Authorization: Bearer $TOKEN" \
  "$BASE/umbraco/management/api/v1/package/created/$PACKAGE_ID/download/" \
  -o "$PACKAGE_PROJECT/Migrations/package.zip"
unzip -tq "$PACKAGE_PROJECT/Migrations/package.zip" >/dev/null
echo "    $(du -h "$PACKAGE_PROJECT/Migrations/package.zip" | cut -f1) $PACKAGE_PROJECT/Migrations/package.zip"

stop_site
trap - EXIT

echo "4/4 Packing"
rm -rf "$OUT"
mkdir -p "$OUT"
for project in CleanBean.Core CleanBean.Membership CleanBean.Backoffice CleanBean.Headless CleanBean; do
  dotnet pack "$ROOT/template/$project/$project.csproj" -c Release --nologo -v quiet -p:Version="$VERSION" -o "$OUT"
done
dotnet pack "$ROOT/template-pack.csproj" -c Release --nologo -v quiet -p:PackageVersion="$VERSION" -o "$OUT"

echo "Packages:"
ls -1 "$OUT"
