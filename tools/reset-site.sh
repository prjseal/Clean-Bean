#!/usr/bin/env bash
# Deletes the dev site's database, indexes, caches and logs, so the next start
# is a cold boot: a fresh install that imports everything from uSync/.
# The site must be stopped first.
set -euo pipefail
SITE="$(cd "$(dirname "$0")/../template/CleanBean.Site" && pwd)"
rm -rf "$SITE/umbraco/Data" "$SITE/umbraco/Logs"
echo "Reset $SITE: the next start is a cold boot."
