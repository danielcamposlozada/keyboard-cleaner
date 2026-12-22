#!/bin/sh
# Builds linux/dist/keyboard-cleaner_<version>_all.deb
set -eu
umask 022
cd "$(dirname "$0")/.."
VERSION=$(cat ../VERSION)
PKG="build/keyboard-cleaner_${VERSION}_all"
rm -rf ./build
mkdir -p "$PKG/DEBIAN" dist "$PKG/usr/bin"
install -Dm755 keyboard_cleaner.py "$PKG/usr/lib/keyboard-cleaner/keyboard_cleaner.py"
install -Dm755 kc-helper "$PKG/usr/lib/keyboard-cleaner/kc-helper"
ln -s ../lib/keyboard-cleaner/keyboard_cleaner.py "$PKG/usr/bin/keyboard-cleaner"
install -Dm644 data/io.github.danielcamposlozada.keyboardcleaner.policy \
  "$PKG/usr/share/polkit-1/actions/io.github.danielcamposlozada.keyboardcleaner.policy"
install -Dm644 data/io.github.danielcamposlozada.KeyboardCleaner.desktop \
  "$PKG/usr/share/applications/io.github.danielcamposlozada.KeyboardCleaner.desktop"
install -Dm644 data/keyboard-cleaner.svg "$PKG/usr/share/icons/hicolor/scalable/apps/keyboard-cleaner.svg"
install -Dm644 ../LICENSE "$PKG/usr/share/doc/keyboard-cleaner/copyright"
SIZE=$(du -sk "$PKG/usr" | cut -f1)
sed -e "s/@VERSION@/$VERSION/" -e "s/@SIZE@/$SIZE/" debian/control.in > "$PKG/DEBIAN/control"
install -m755 debian/postinst "$PKG/DEBIAN/postinst"
install -m755 debian/postinst "$PKG/DEBIAN/postrm"
dpkg-deb --root-owner-group --build "$PKG" dist/ >/dev/null
echo "dist/keyboard-cleaner_${VERSION}_all.deb"
