#!/bin/bash
# Builds a universal (Apple Silicon + Intel) "Claude Usage.app" and wraps it in a .dmg.
# Used by the GitHub release workflow; also works on any Mac with Xcode or the Command Line Tools.
#
#   scripts/make-dmg.sh [version]      e.g. scripts/make-dmg.sh 1.0.0
#
# Output: dist/ClaudeUsage.dmg (and dist/version.txt, read by make-appcast.sh)
set -euo pipefail
cd "$(dirname "$0")/.."

VERSION="${1:-$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' Info.plist)}"
VERSION="${VERSION#v}"
# Not a version tag (a test build from a branch): use 0.0.<run number>, like the Windows build.
[[ "$VERSION" =~ ^[0-9] ]] || VERSION="0.0.${GITHUB_RUN_NUMBER:-0}"
NAME="Claude Usage"
SPARKLE_DIR="$(scripts/fetch-sparkle.sh)" || exit 1
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
APP="$WORK/$NAME.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources" "$APP/Contents/Frameworks" dist

echo "Compiling for Apple Silicon and Intel…"
for arch in arm64 x86_64; do
  swiftc -O -parse-as-library -target "$arch-apple-macos13.0" Sources/*.swift \
    -F "$SPARKLE_DIR" -framework Sparkle -Xlinker -rpath -Xlinker @executable_path/../Frameworks \
    -o "$WORK/ClaudeUsageBar-$arch"
done
lipo -create "$WORK/ClaudeUsageBar-arm64" "$WORK/ClaudeUsageBar-x86_64" -output "$APP/Contents/MacOS/ClaudeUsageBar"

ditto "$SPARKLE_DIR/Sparkle.framework" "$APP/Contents/Frameworks/Sparkle.framework"

cp Info.plist "$APP/Contents/Info.plist"
cp Resources/AppIcon.icns "$APP/Contents/Resources/AppIcon.icns"
# Sparkle compares CFBundleVersion with the appcast's sparkle:version, so both are the release version.
/usr/libexec/PlistBuddy -c "Set :CFBundleShortVersionString $VERSION" "$APP/Contents/Info.plist"
/usr/libexec/PlistBuddy -c "Set :CFBundleVersion $VERSION" "$APP/Contents/Info.plist"

# Ad-hoc signature: enough for macOS to run it after "Open Anyway". A Developer ID
# signature plus notarization (Apple Developer Program) would remove that step.
codesign --force --deep --sign - "$APP"
codesign --verify --deep --strict "$APP"

echo "Making the disk image…"
echo "$VERSION" > dist/version.txt
DMG="dist/ClaudeUsage.dmg"  # fixed name, so ".../releases/latest/download/ClaudeUsage.dmg" always works
rm -f "$DMG"

# Designed window (background with arrow, fixed size, icon positions, app icon as the disk icon),
# laid out by dmgbuild. If that can't run (no network for pip, say), fall back to a plain image.
if python3 -m venv "$WORK/venv" >/dev/null 2>&1 \
   && "$WORK/venv/bin/pip" install --quiet dmgbuild >/dev/null 2>&1; then
  BG="$WORK/background.tiff"
  tiffutil -cathidpicheck Resources/dmg-background.png Resources/dmg-background@2x.png -out "$BG" >/dev/null 2>&1 \
    || BG="Resources/dmg-background.png"
  if "$WORK/venv/bin/dmgbuild" -s scripts/dmg-settings.py \
       -D app="$APP" -D background="$BG" -D icon="Resources/AppIcon.icns" \
       "$NAME" "$DMG"; then
    echo "Created $DMG (designed window)"
    exit 0
  fi
  echo "dmgbuild failed; making a plain disk image instead." >&2
fi

STAGE="$WORK/dmg"
mkdir -p "$STAGE"
ditto "$APP" "$STAGE/$NAME.app"
ln -s /Applications "$STAGE/Applications"
rm -f "$DMG"
hdiutil create -volname "$NAME" -srcfolder "$STAGE" -ov -format UDZO "$DMG" >/dev/null
echo "Created $DMG (plain window)"
