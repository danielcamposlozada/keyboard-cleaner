#!/bin/sh
# Builds linux/dist/keyspa_<version>_all.deb
set -eu
umask 022
cd "$(dirname "$0")/.."
VERSION=$(cat ../VERSION)
PKG="build/keyspa_${VERSION}_all"
rm -rf ./build
mkdir -p "$PKG/DEBIAN" dist "$PKG/usr/bin"
install -Dm755 keyspa.py "$PKG/usr/lib/keyspa/keyspa.py"
install -Dm755 keyspa-helper "$PKG/usr/lib/keyspa/keyspa-helper"
ln -s ../lib/keyspa/keyspa.py "$PKG/usr/bin/keyspa"
# Alias del nombre anterior: así un inicio automático viejo sigue funcionando
# (la app lo migra a keyspa.desktop la primera vez que arranca).
ln -s keyspa "$PKG/usr/bin/keyboard-cleaner"
install -Dm644 data/io.github.danielcamposlozada.keyspa.policy \
  "$PKG/usr/share/polkit-1/actions/io.github.danielcamposlozada.keyspa.policy"
install -Dm644 data/io.github.danielcamposlozada.KeySpa.desktop \
  "$PKG/usr/share/applications/io.github.danielcamposlozada.KeySpa.desktop"

# Icono: SVG + PNG renderizados con GdkPixbuf
install -Dm644 data/keyspa.svg "$PKG/usr/share/icons/hicolor/scalable/apps/keyspa.svg"
for s in 16 22 24 32 48 64 128 256 512; do
  mkdir -p "$PKG/usr/share/icons/hicolor/${s}x${s}/apps"
done
python3 - "$PKG/usr/share/icons/hicolor" <<'EOF'
import sys
import gi
gi.require_version("GdkPixbuf", "2.0")
from gi.repository import GdkPixbuf
root = sys.argv[1]
for s in (16, 22, 24, 32, 48, 64, 128, 256, 512):
    pb = GdkPixbuf.Pixbuf.new_from_file_at_size("data/keyspa.svg", s, s)
    pb.savev(f"{root}/{s}x{s}/apps/keyspa.png", "png", [], [])
EOF
chmod 644 "$PKG"/usr/share/icons/hicolor/*/apps/keyspa.png

# Tipografías del sistema de diseño (OFL): Heebo e IBM Plex Mono
for f in data/fonts/*; do
  install -Dm644 "$f" "$PKG/usr/share/keyspa/fonts/$(basename "$f")"
done

install -Dm644 ../LICENSE "$PKG/usr/share/doc/keyspa/copyright"
cat data/fonts/OFL-Heebo.txt > "$PKG/usr/share/doc/keyspa/fonts-OFL.txt"
printf '\n\n' >> "$PKG/usr/share/doc/keyspa/fonts-OFL.txt"
cat data/fonts/OFL-IBMPlexMono.txt >> "$PKG/usr/share/doc/keyspa/fonts-OFL.txt"
chmod 644 "$PKG/usr/share/doc/keyspa/fonts-OFL.txt"
SIZE=$(du -sk "$PKG/usr" | cut -f1)
sed -e "s/@VERSION@/$VERSION/" -e "s/@SIZE@/$SIZE/" debian/control.in > "$PKG/DEBIAN/control"
install -m755 debian/postinst "$PKG/DEBIAN/postinst"
install -m755 debian/postinst "$PKG/DEBIAN/postrm"
dpkg-deb --root-owner-group --build "$PKG" dist/ >/dev/null
echo "dist/keyspa_${VERSION}_all.deb"
