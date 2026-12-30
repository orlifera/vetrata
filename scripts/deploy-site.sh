#!/bin/bash
# Publish the landing page (site/) to Netlify with the app from a GitHub release.
#   scripts/deploy-site.sh               # the latest release
#   scripts/deploy-site.sh v1.0.0        # or a tagged one
#   DRY_RUN=1 scripts/deploy-site.sh     # only build site/dist
# Needs: gh and netlify, both signed in. NETLIFY_SITE picks another site.
# The app comes from the release, never from this Mac: a local build carries the
# name on the signing certificate.
set -euo pipefail
cd "$(dirname "$0")/.."

TAG="${1:-$(gh release view --json tagName -q .tagName)}"
VERSION="${TAG#v}"
OUT=site/dist
rm -rf "$OUT" && mkdir -p "$OUT"
gh release download "$TAG" --dir "$OUT" --pattern Vetrata.zip

# GitHub records a checksum for every file in a release.
WANT=$(gh release view "$TAG" --json assets -q '.assets[]|select(.name=="Vetrata.zip")|.digest')
SHA=$(shasum -a 256 "$OUT/Vetrata.zip" | awk '{print $1}')
[ "$WANT" = "sha256:$SHA" ] || { echo "Checksum mismatch: $SHA, expected $WANT" >&2; exit 1; }
SIZE=$(stat -f %z "$OUT/Vetrata.zip" | awk '{printf "%.1f", $1/1000000}')

# The Windows version is linked from its own release, a pre-release with a tag like windows-v0.1.0.
WIN=$(gh release list --limit 50 --json tagName,publishedAt -q '[.[]|select(.tagName|startswith("windows-v"))]|sort_by(.publishedAt)|last|.tagName // empty')
[ -n "$WIN" ] || { echo "There is no Windows release to link" >&2; exit 1; }
WIN_URL="$(gh repo view --json url -q .url)/releases/download/$WIN"
WIN_MB=$(gh release view "$WIN" --json assets -q '.assets[]|select(.name=="Vetrata-win-x64.zip")|.size' | awk '{printf "%.0f", $1/1000000}')

sed -e "s#WINDOWS_URL#$WIN_URL#g" -e "s/WINDOWS_MB/$WIN_MB/g" -e "s/SHA_PLACEHOLDER/$SHA/g" -e "s/SIZE_MB/$SIZE/g" -e "s/Vetrata VERSION/Vetrata $VERSION/g" -e "s/APP_VERSION/$VERSION/g" site/index.html > "$OUT/index.html"
sed "s/TODAY/$(date +%F)/" site/sitemap.xml > "$OUT/sitemap.xml"
cp site/icon.png site/*.jpg site/*.webp site/*.txt site/_headers site/_redirects site/marcellus.woff2 "$OUT/"
echo "Built $OUT with Vetrata $VERSION ($SIZE MB)"

[ "${DRY_RUN:-}" = 1 ] && exit 0
netlify deploy --prod --no-build --dir "$OUT" --site "${NETLIFY_SITE:-vetrata-app}"

