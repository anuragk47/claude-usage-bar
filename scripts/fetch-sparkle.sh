#!/bin/bash
# Downloads Sparkle (the Mac auto-update framework) once into .build/, checks it against a pinned
# SHA-256, and prints the folder it's in. Used by build.sh, make-dmg.sh and make-appcast.sh.
#
#   SPARKLE_DIR="$(scripts/fetch-sparkle.sh)"
#   → "$SPARKLE_DIR/Sparkle.framework", "$SPARKLE_DIR/bin/sign_update", …
#
# To move to a newer Sparkle: change both values below (the hash is on the line `shasum -a 256`
# prints for the new Sparkle-X.Y.Z.tar.xz from https://github.com/sparkle-project/Sparkle/releases).
set -euo pipefail
cd "$(dirname "$0")/.."

SPARKLE_VERSION="2.10.1"
SPARKLE_SHA256="1a856d2a9edb8e628de88121d7be04cf0e2167f8641650b78fca00b14244cf27"

DIR=".build/sparkle-$SPARKLE_VERSION"
if [ ! -d "$DIR/Sparkle.framework" ]; then
  mkdir -p .build
  TMP="$(mktemp -d)"
  trap 'rm -rf "$TMP"' EXIT
  echo "Downloading Sparkle ${SPARKLE_VERSION}…" >&2
  curl -fsSL -o "$TMP/sparkle.tar.xz" \
    "https://github.com/sparkle-project/Sparkle/releases/download/$SPARKLE_VERSION/Sparkle-$SPARKLE_VERSION.tar.xz"
  echo "$SPARKLE_SHA256  $TMP/sparkle.tar.xz" | shasum -a 256 -c - >/dev/null \
    || { echo "Sparkle download doesn't match the pinned checksum; not using it." >&2; exit 1; }
  mkdir -p "$TMP/x"
  tar -xf "$TMP/sparkle.tar.xz" -C "$TMP/x" ./Sparkle.framework ./bin
  rm -rf "$DIR"
  mv "$TMP/x" "$DIR"
fi
echo "$(pwd)/$DIR"
