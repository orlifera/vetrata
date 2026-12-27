#!/bin/bash
# Builds Vetrata from this folder and installs it on this Mac.
#   ./scripts/install.sh [version]
# Signs with your Apple Development certificate if there is one, so the app keeps one identity between
# builds. The certificate's name can be read inside the app: do not share this build.
set -euo pipefail
cd "$(dirname "$0")/.."
DEST=/Applications/Vetrata.app
ID=$(security find-identity -v -p codesigning | awk '/"Apple Development/{print $2; exit}')
[ -n "$ID" ] || echo "No Apple Development certificate: signing ad-hoc."
VETRATA_SIGN="${ID:--}" ./scripts/build.sh "${1:-}"
rm -f dist/*.zip   # these are for releases, and this build is not
TMP=$(mktemp -d); trap 'rm -rf "$TMP"' EXIT
running() { pgrep -f "^$DEST/Contents/MacOS/Vetrata" >/dev/null; }
pkill -f "^$DEST/Contents/MacOS/Vetrata" 2>/dev/null || true
for _ in $(seq 1 20); do running || break; sleep 0.5; done
if running; then echo "Vetrata did not quit"; exit 1; fi
[ -d "$DEST" ] && mv "$DEST" "$TMP/previous.app"
ditto dist/Vetrata.app "$DEST" || { rm -rf "$DEST"; [ -d "$TMP/previous.app" ] && mv "$TMP/previous.app" "$DEST"; echo "Could not write to $DEST"; exit 1; }
open "$DEST"; echo "Installed in $DEST"
