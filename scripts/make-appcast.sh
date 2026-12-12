#!/bin/bash
# Signs dist/ClaudeUsage.dmg for Sparkle and writes dist/appcast.xml, the update feed the Mac app
# reads from the latest release. Run by the release workflow after make-dmg.sh.
#
#   SPARKLE_PRIVATE_KEY=… scripts/make-appcast.sh v1.1.0 [owner/repo]
#
# SPARKLE_PRIVATE_KEY is the key exported with Sparkle's `generate_keys -x` (a GitHub secret).
# Before writing the feed, the signature is checked against the public key in Info.plist, so a
# release can't go out that installed copies would refuse.
set -euo pipefail
cd "$(dirname "$0")/.."

TAG="${1:?usage: make-appcast.sh vX.Y.Z [owner/repo]}"
REPO="${2:-${GITHUB_REPOSITORY:-anuragk47/claude-usage-bar}}"
DMG="dist/ClaudeUsage.dmg"
VERSION="$(cat dist/version.txt)"
MIN_MACOS="$(/usr/libexec/PlistBuddy -c 'Print :LSMinimumSystemVersion' Info.plist)"
PUBLIC_KEY="$(/usr/libexec/PlistBuddy -c 'Print :SUPublicEDKey' Info.plist)"

fail() { echo "::error::$1" >&2; exit 1; }
[ -f "$DMG" ] || fail "$DMG not found; run scripts/make-dmg.sh first."
[ -n "${SPARKLE_PRIVATE_KEY:-}" ] \
  || fail "The SPARKLE_PRIVATE_KEY secret isn't set, so this release can't be offered as a Mac update. See 'Mac updates' in the README's developer notes."
case "$PUBLIC_KEY" in
  ""|REPLACE_*) fail "Info.plist has no SUPublicEDKey yet. Put the public key from generate_keys there." ;;
esac

SPARKLE_DIR="$(scripts/fetch-sparkle.sh)" || exit 1
SIGNATURE="$(printf '%s' "$SPARKLE_PRIVATE_KEY" | "$SPARKLE_DIR/bin/sign_update" --ed-key-file - -p "$DMG")"
LENGTH="$(stat -f%z "$DMG" 2>/dev/null || stat -c%s "$DMG")"

# Check the signature with the key the app ships with (catches a secret from a different key pair).
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
python3 -m venv "$WORK/venv" >/dev/null
"$WORK/venv/bin/pip" install --quiet cryptography >/dev/null
"$WORK/venv/bin/python" -I scripts/check-update-signature.py "$DMG" "$SIGNATURE" "$PUBLIC_KEY" \
  || fail "The update signature doesn't match SUPublicEDKey in Info.plist: the secret and the public key come from different key pairs."

PUBDATE="$(LC_ALL=C date -u '+%a, %d %b %Y %H:%M:%S +0000')"
cat > dist/appcast.xml <<EOF
<?xml version="1.0" encoding="utf-8"?>
<rss version="2.0" xmlns:sparkle="http://www.andymatuschak.org/xml-namespaces/sparkle">
  <channel>
    <title>Claude Usage</title>
    <link>https://github.com/$REPO</link>
    <item>
      <title>Version $VERSION</title>
      <link>https://github.com/$REPO/releases/tag/$TAG</link>
      <pubDate>$PUBDATE</pubDate>
      <sparkle:version>$VERSION</sparkle:version>
      <sparkle:shortVersionString>$VERSION</sparkle:shortVersionString>
      <sparkle:minimumSystemVersion>$MIN_MACOS</sparkle:minimumSystemVersion>
      <enclosure url="https://github.com/$REPO/releases/download/$TAG/ClaudeUsage.dmg"
                 length="$LENGTH" type="application/octet-stream"
                 sparkle:edSignature="$SIGNATURE"/>
    </item>
  </channel>
</rss>
EOF
echo "Wrote dist/appcast.xml for $VERSION"
