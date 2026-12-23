#!/bin/sh
# Builds "KeySpa.app" into ./build.
# Signs with the first "Apple Development" identity if present (keeps the
# Accessibility permission across rebuilds); falls back to ad-hoc signing.
set -eu
cd "$(dirname "$0")/.."

APP="build/KeySpa.app"
VERSION="${VERSION:-$(cat VERSION)}"

# UNIVERSAL=1 builds for Apple Silicon + Intel.
ARCH_ARGS=""
[ "${UNIVERSAL:-0}" = 1 ] && ARCH_ARGS="--arch arm64 --arch x86_64"
swift build -c release --product KeySpa $ARCH_ARGS
BIN="$(swift build -c release --show-bin-path $ARCH_ARGS)/KeySpa"

rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$BIN" "$APP/Contents/MacOS/KeySpa"
sed "s/__VERSION__/$VERSION/g" Resources/Info.plist > "$APP/Contents/Info.plist"

# Icon: built from Resources/AppIcon-1024.png (rendered from linux/data/keyspa.svg)
SRC_ICON=Resources/AppIcon-1024.png
if [ ! -f build/AppIcon.icns ] || [ "$SRC_ICON" -nt build/AppIcon.icns ]; then
    ICONSET=build/AppIcon.iconset
    rm -rf "$ICONSET" && mkdir -p "$ICONSET"
    for s in 16 32 128 256 512; do
        sips -z $s $s "$SRC_ICON" --out "$ICONSET/icon_${s}x${s}.png" >/dev/null
        d=$((s * 2))
        sips -z $d $d "$SRC_ICON" --out "$ICONSET/icon_${s}x${s}@2x.png" >/dev/null
    done
    iconutil -c icns "$ICONSET" -o build/AppIcon.icns
fi
cp build/AppIcon.icns "$APP/Contents/Resources/AppIcon.icns"

IDENTITY="${SIGN_IDENTITY:-$(security find-identity -p codesigning -v 2>/dev/null \
    | sed -n 's/.*"\(Apple Development[^"]*\)".*/\1/p' | head -1)}"
codesign --force --sign "${IDENTITY:--}" "$APP"
echo "Built $APP (v$VERSION, signed: ${IDENTITY:-ad-hoc})"
