#!/usr/bin/env bash
# One-off port of the Clean Bean site from the tutorial repository
# (prjseal/umbraco-18-tutorial, src/CleanBean.Site) into this repository's
# project layout. It was run once, on 2026-12-13, to start the starter kit,
# and the result was then edited by hand (plan section 4). It is kept as the
# record of where each file came from. Do not run it again over the edited
# tree: it overwrites the files it copies.
#
# Usage: tools/port-from-tutorial.sh /path/to/umbraco-18-tutorial
set -euo pipefail

SRC_REPO="${1:?path to the umbraco-18-tutorial checkout}"
HERE="$(cd "$(dirname "$0")/.." && pwd)"
SRC="$SRC_REPO/src/CleanBean.Site"
T="$HERE/template"
COMMIT="$(git -C "$SRC_REPO" rev-parse HEAD)"

if [ -n "$(git -C "$SRC_REPO" status --porcelain -- src 00-html-css-js tutorial/acceptance)" ]; then
  echo "The source has uncommitted changes under src/, 00-html-css-js/ or tutorial/acceptance/." >&2
  exit 1
fi

# copy_cs <project> <source file relative to the site> <destination folder in the project>
copy_cs() {
  local project="$1" from="$2" to="$3"
  mkdir -p "$T/CleanBean.$project/$to"
  sed -E \
    -e "s/^namespace CleanBean\.Site\.Controllers\.Cafe;/namespace CleanBean.$project.Controllers;/" \
    -e "s/^namespace CleanBean\.Site\.Persistence\.Migrations;/namespace CleanBean.$project.Persistence.Migrations;/" \
    -e "s/^namespace CleanBean\.Site\.Constants;/namespace CleanBean.Core;/" \
    -e "s/^namespace CleanBean\.Site\.([A-Za-z.]+);/namespace CleanBean.$project.\1;/" \
    -e "s/^using CleanBean\.Site\.(Extensions|Services|Persistence|Security)([A-Za-z.]*);/using CleanBean.Core.\1\2;/" \
    -e "s/^using CleanBean\.Site\.Controllers\.Cafe;/using CleanBean.$project.Controllers;/" \
    -e "s/^using CleanBean\.Site\.(Models|Composing|Controllers);/using CleanBean.$project.\1;/" \
    -e "s/Constants\.CleanBeanContent\./SiteContent./g" \
    -e "s/class CleanBeanContent/class SiteContent/" \
    -e "s/([^.A-Za-z])Constants\.(CafeSection|OrderOptions|UsualOrderOptions)\./\1\2./g" \
    "$SRC/$from" > "$T/CleanBean.$project/$to/$(basename "$from")"
}

# Core: no dependency on members, the backoffice section or generated models.
copy_cs Core Controllers/ContactSurfaceController.cs Controllers
copy_cs Core Models/ContactFormModel.cs Models
copy_cs Core Services/SiteSearchService.cs Services
copy_cs Core Services/CafeData.cs Services
copy_cs Core Extensions/CafeTime.cs Extensions
copy_cs Core Extensions/FormStateExtensions.cs Extensions
copy_cs Core Extensions/PublishedContentExtensions.cs Extensions
copy_cs Core Constants/CafeSection.cs Constants
copy_cs Core Constants/CleanBeanContent.cs Constants
mv "$T/CleanBean.Core/Constants/CleanBeanContent.cs" "$T/CleanBean.Core/Constants/SiteContent.cs"
copy_cs Core Constants/OrderOptions.cs Constants
copy_cs Core Constants/UsualOrderOptions.cs Constants
copy_cs Core Security/ClientIp.cs Security
copy_cs Core Persistence/Dtos.cs Persistence
copy_cs Core Persistence/Migrations/CleanBeanMigrationComposer.cs Persistence/Migrations
copy_cs Core Persistence/Migrations/CleanBeanMigrations.cs Persistence/Migrations
copy_cs Core Composing/CafeServicesComposer.cs Composing
copy_cs Core Composing/SiteSearchComposer.cs Composing
copy_cs Core Composing/StartupDatabase.cs Composing

# Membership: the member forms and the member area's provisioning.
for c in MemberAuth MemberRegister Message Order PasswordReset UsualOrder; do
  copy_cs Membership "Controllers/${c}SurfaceController.cs" Controllers
done
for m in ForgotPassword Login Message Order Register ResetPassword UsualOrder; do
  copy_cs Membership "Models/${m}FormModel.cs" Models
done
copy_cs Membership Composing/MembershipProvisioningComposer.cs Composing

# Backoffice: the Café section, its API and the 2FA provider.
copy_cs Backoffice Controllers/Cafe/CafeInboxController.cs Controllers
copy_cs Backoffice Composing/CafeInboxApiComposer.cs Composing
copy_cs Backoffice Composing/CafeStaffProvisioningComposer.cs Composing
copy_cs Backoffice Composing/TwoFactorAuthComposer.cs Composing
copy_cs Backoffice Security/UmbracoUserAppAuthenticator.cs Security
mkdir -p "$T/CleanBean.Backoffice/wwwroot/App_Plugins"
cp -R "$SRC/App_Plugins/CleanBeanCafe" "$T/CleanBean.Backoffice/wwwroot/App_Plugins/CafeInbox"
cp -R "$SRC/App_Plugins/TwoFactorProviders" "$T/CleanBean.Backoffice/wwwroot/App_Plugins/TwoFactorProviders"

# Models: the committed Models Builder output.
cp "$SRC"/umbraco/models/*.generated.cs "$T/CleanBean.Models/"

# Site: views, uSync and the demo photos.
rm -rf "$T/CleanBean.Site/Views" "$T/CleanBean.Site/uSync"
cp -R "$SRC/Views" "$T/CleanBean.Site/Views"
cp -R "$SRC/uSync" "$T/CleanBean.Site/uSync"
mkdir -p "$T/CleanBean.Site/wwwroot"
( cd "$SRC" && git ls-files wwwroot/media ) | while read -r f; do
  mkdir -p "$T/CleanBean.Site/$(dirname "$f")"
  cp "$SRC/$f" "$T/CleanBean.Site/$f"
done

# Front-end source (owner decision D3): this repository owns it from here on.
mkdir -p "$HERE/frontend"
rm -rf "$HERE/frontend/css" "$HERE/frontend/js" "$HERE/frontend/fonts"
cp -R "$SRC_REPO/00-html-css-js/css" "$SRC_REPO/00-html-css-js/js" "$SRC_REPO/00-html-css-js/fonts" "$HERE/frontend/"
cp "$SRC_REPO/00-html-css-js/favicon.svg" "$HERE/frontend/favicon.svg"

# Acceptance suite (the five end to end specs, without the feature specs
# that make the tutorial's documentation media).
mkdir -p "$HERE/acceptance/tests"
cp "$SRC_REPO"/tutorial/acceptance/tests/*.js "$HERE/acceptance/tests/"
cp "$SRC_REPO/tutorial/acceptance/package.json" "$SRC_REPO/tutorial/acceptance/playwright.config.js" "$HERE/acceptance/"
cp "$SRC_REPO/tools/mail-sink.js" "$HERE/acceptance/mail-sink.js"

cat > "$HERE/tools/PORT-SOURCE.md" <<NOTE
# Where the port came from

The site was ported from \`prjseal/umbraco-18-tutorial\` by
\`tools/port-from-tutorial.sh\` on $(date -u +%Y-%m-%d).

- Source commit: \`$COMMIT\`
- Source folders: \`src/CleanBean.Site\` (Umbraco 19.0.0, net11.0, uSync 19.0.0),
  \`00-html-css-js/css\`, \`js\`, \`fonts\` and \`favicon.svg\`,
  \`tutorial/acceptance/tests\` and \`tools/mail-sink.js\`

Left behind on purpose (plan section 4, item 7): \`Program.cs\` and the
\`appsettings*.json\` files (rewritten here), \`Hosting/StaleBinaryCleanup.cs\`,
\`Composing/SingleServerComposer.cs\`, \`appsettings.Production.json\`, the
UmbHost deploy workflow, and every real address, login and secret.
NOTE
echo "Ported from $COMMIT"
