<div align="center">
  <img src="docs/icon.png" width="128" alt="KeySpa icon: a keyboard with cleaning bubbles">
  <h1>KeySpa</h1>
  <p><b>Lock your keyboard (and mouse or trackpad) while you clean it — free and open source, for Linux and macOS.</b></p>
  <a href="https://github.com/danielcamposlozada/keyspa/releases/latest"><img src="https://img.shields.io/github/v/release/danielcamposlozada/keyspa?style=flat-square" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/platform-Linux%20%7C%20macOS-1f3fe0?style=flat-square" alt="Platforms: Linux and macOS">
  <a href="https://github.com/danielcamposlozada/keyspa/actions/workflows/swift.yml"><img src="https://img.shields.io/github/actions/workflow/status/danielcamposlozada/keyspa/swift.yml?branch=main&style=flat-square" alt="Build status"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/danielcamposlozada/keyspa?style=flat-square" alt="MIT license"></a>
  <p><a href="https://github.com/danielcamposlozada/keyspa/releases/latest">Download</a> · <a href="https://noamdan.com/en/keyspa">Website</a> · <a href="README.es.md">Español</a></p>
  <img src="docs/screenshots/cortina.png" width="900" alt="KeySpa black lock screen showing 'Keyboard locked' (in Spanish), the Control + U unlock shortcut and a countdown timer">
</div>

**KeySpa** (formerly *Keyboard Cleaner*) is a small app that disables your keyboard — and optionally your mouse or trackpad — so you can wipe it without typing, clicking or deleting anything by accident. It sits in the system tray (Linux) or menu bar (macOS), covers every screen with a black curtain, and unlocks with **Control + U** or automatically after at most 10 minutes. It replaces shutting down the computer just to clean it.

> The app interface is currently in **Spanish**. Screenshots show the Linux version.

## Features

- **Clean keyboard**: locks only the keyboard; the mouse/trackpad keeps working and an on-screen unlock button is shown.
- **Clean keyboard and mouse**: locks keys, clicks, movement and scrolling.
- Black full-screen curtain with a countdown on every monitor (dust is easier to see on a dark screen).
- Unlock with **Control + U**, or automatically after 30 s, 1, 2, 5 or 10 minutes. There is no "never": the timer is the safety net.
- Optionally blocks volume, brightness and media keys too.
- Optional sounds and open at login.

## Screenshots

| Main window | Dark mode | Tray menu |
| :---: | :---: | :---: |
| <img src="docs/screenshots/ventana.png" width="260" alt="KeySpa window with two buttons: clean keyboard, or clean keyboard and mouse"> | <img src="docs/screenshots/ventana-oscuro.png" width="260" alt="KeySpa window in dark mode"> | <img src="docs/screenshots/bandeja.png" width="260" alt="KeySpa system tray menu with lock actions and settings"> |

**Keyboard and mouse locked**

<img src="docs/screenshots/cortina-mouse.png" width="820" alt="KeySpa lock screen when both keyboard and mouse are locked">

## How do I lock my keyboard to clean it on Linux?

1. Download `keyspa_X.Y.Z_all.deb` from the [latest release](https://github.com/danielcamposlozada/keyspa/releases/latest).
2. Double-click it, or run `sudo apt install ./keyspa_*.deb`.
3. Open **KeySpa** from the app menu and click **Limpiar teclado** (clean keyboard).
4. Clean. Press **Control + U** when you are done.

Tested on Linux Mint 22 (Cinnamon). The `.deb` targets Debian-based distributions such as Ubuntu and Debian. The tray icon needs XApp (`gir1.2-xapp-1.0`); without it you use the window. From a terminal or a keyboard shortcut: `keyspa --teclado` (keyboard) or `keyspa --todo` (keyboard and mouse). Installing the package removes the old `keyboard-cleaner` one.

## How do I lock my keyboard to clean it on a Mac?

1. Download `KeySpa-X.Y.Z.zip` from the [latest release](https://github.com/danielcamposlozada/keyspa/releases/latest), unzip it and move **KeySpa** to **Applications**.
2. The app is not notarized by Apple, so macOS blocks it the first time. Try to open it, then go to **System Settings → Privacy & Security** and click **Open Anyway**. (Or run `xattr -dr com.apple.quarantine /Applications/KeySpa.app`.)
3. Grant the **Accessibility** permission when asked.
4. Click the KeySpa icon in the menu bar and choose what to lock. Press **Control + U** to unlock.

Requires macOS 14 or later, Apple Silicon or Intel. If you used *Keyboard Cleaner* before, delete the old app; macOS asks for the permission again.

## How does KeySpa block the keyboard?

- **Linux**: a small helper (`keyspa-helper`) runs as root through `pkexec` and takes exclusive hold of the input devices with `EVIOCGRAB`, so no program receives their events. The installed polkit rule lets the user sitting at the machine run it without a password. The helper releases everything on Control + U, when the timer ends (10 minutes maximum, enforced by the helper itself) or if the app closes for any reason.
- **macOS**: a HID-level event tap swallows the events, which is why it needs the Accessibility permission.

## FAQ

### Can I get locked out?
No. Control + U unlocks at any time, and the timer unlocks by itself after 10 minutes at most.

### Does it block the power button?
On Linux, yes, while "block volume, brightness and multimedia" is on. On Mac, the power / Touch ID button cannot be blocked by software.

### Does KeySpa record what I type?
No. Keys are discarded while locked; the app only watches for Control + U. It has no network features.

### Is it free?
Yes, free and open source under the MIT license.

### Does it clean the keyboard for me?
No. It only locks input. Use a soft, slightly damp cloth and follow your manufacturer's advice.

## Command line (macOS)

```sh
make install          # installs `keylock` in /usr/local/bin
keylock               # locks keyboard + trackpad until Control + U
keylock -t 120        # auto-unlock after 120 s
keylock -k            # keyboard only
keylock --allow-system-keys
keylock -d            # debug mode
```

## Building from source

```sh
git clone https://github.com/danielcamposlozada/keyspa.git && cd keyspa

# macOS (Swift 6.2+)
make install-app      # build, sign and install in /Applications
make release          # universal, ad-hoc signed zip in build/

# Linux
cd linux
make deb              # dist/keyspa_<version>_all.deb
make install          # install it (asks for your password)
```

`scripts/bundle.sh` signs with the first "Apple Development" identity it finds, so the Accessibility permission survives rebuilds; otherwise it signs ad-hoc.

| Path | Contents |
| --- | --- |
| `Sources/KeylockCore` | `InputLocker`: the shared event tap |
| `Sources/keylock` | original command-line tool |
| `Sources/KeySpa` | macOS menu bar app |
| `linux/` | Linux app (Python + GTK 3), helper and `.deb` packaging |

## Contributing

Bug reports and pull requests are welcome: see [CONTRIBUTING.md](CONTRIBUTING.md). Security issues: [SECURITY.md](SECURITY.md). Changes: [CHANGELOG.md](CHANGELOG.md).

## Credits

KeySpa is based on [kfv/keylock](https://github.com/kfv/keylock) by Faraz Vahedi (MIT): it keeps the command-line tool and adds the macOS and Linux apps. Fonts: Heebo and IBM Plex Mono (SIL OFL). Made by [Daniel Campos](https://noamdan.com/en/keyspa).

## License

[MIT](LICENSE).
