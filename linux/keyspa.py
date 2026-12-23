#!/usr/bin/python3
"""KeySpa para Linux (antes «Keyboard Cleaner»): bloquea el teclado (y si
quieres el mouse) para limpiarlo sin escribir nada por accidente.

La app vive en la bandeja del sistema y tiene una ventana pequeña. El bloqueo
real lo hace keyspa-helper (como root vía pkexec) con EVIOCGRAB; esta app solo
muestra la cortina negra, la cuenta regresiva y le avisa al helper cuándo
soltar.

Diseño: el sistema de noamdan.com (concreto, tinta, monolitos negros, cobalto,
Heebo 900 + IBM Plex Mono). Basado en keylock (MIT) de kfv.
"""
import ctypes
import json
import os
import shutil
import subprocess
import sys
import time

import gi

gi.require_version("Gtk", "3.0")
gi.require_version("Gdk", "3.0")
from gi.repository import Gdk, Gio, GLib, Gtk  # noqa: E402

try:
    gi.require_version("XApp", "1.0")
    from gi.repository import XApp  # noqa: E402
except (ValueError, ImportError):
    XApp = None

APP_ID = "io.github.danielcamposlozada.KeySpa"
NAME = "KeySpa"
ICON = "keyspa"
HERE = os.path.dirname(os.path.realpath(__file__))
HELPER = next((p for p in ("/usr/lib/keyspa/keyspa-helper",
                           os.path.join(HERE, "keyspa-helper")) if os.path.exists(p)),
              "/usr/lib/keyspa/keyspa-helper")
FONT_DIRS = ("/usr/share/keyspa/fonts", os.path.join(HERE, "data", "fonts"))
CONFIG_DIR = os.path.join(GLib.get_user_config_dir(), "keyspa")
CONFIG = os.path.join(CONFIG_DIR, "ajustes.json")
AUTOSTART = os.path.join(GLib.get_user_config_dir(), "autostart", "keyspa.desktop")
OLD_CONFIG = os.path.join(GLib.get_user_config_dir(), "keyboard-cleaner", "ajustes.json")
OLD_AUTOSTART = os.path.join(GLib.get_user_config_dir(), "autostart",
                             "keyboard-cleaner.desktop")
SOUNDS = "/usr/share/sounds/freedesktop/stereo/"

# No existe «nunca»: el temporizador es la red de seguridad.
CHOICES = [30, 60, 120, 300, 600]
DEFAULTS = {"segundos": 120, "multimedia": True, "sonidos": True, "tema": "auto"}
# Apariencia: automático (como el sistema), claro u oscuro.
THEMES = [("auto", "Automático (como el sistema)", "AUTO"),
          ("claro", "Claro", "CLARO"),
          ("oscuro", "Oscuro", "OSCURO")]
THEME_NAMES = {"auto": "Automático", "claro": "Claro", "oscuro": "Oscuro"}


def label_for(s):
    return f"{s} segundos" if s < 60 else ("1 minuto" if s == 60 else f"{s // 60} minutos")


def register_fonts():
    """Registra Heebo e IBM Plex Mono solo para esta app (antes de usar Pango)."""
    try:
        fc = ctypes.CDLL("libfontconfig.so.1")
        fc.FcConfigAppFontAddDir.argtypes = [ctypes.c_void_p, ctypes.c_char_p]
        fc.FcConfigAppFontAddDir.restype = ctypes.c_int
    except (OSError, AttributeError):
        return False
    ok = False
    for d in FONT_DIRS:
        if os.path.isdir(d):
            ok = bool(fc.FcConfigAppFontAddDir(None, d.encode())) or ok
            break
    return ok


def migrate_old_install():
    """Trae los ajustes y el inicio automático de «Keyboard Cleaner»."""
    try:
        if not os.path.exists(CONFIG) and os.path.exists(OLD_CONFIG):
            os.makedirs(CONFIG_DIR, exist_ok=True)
            shutil.copyfile(OLD_CONFIG, CONFIG)
    except OSError:
        pass
    if os.path.exists(OLD_AUTOSTART):
        try:
            os.remove(OLD_AUTOSTART)
            Settings.set_autostart(True)
        except OSError:
            pass


class Settings:
    def __init__(self):
        self.data = dict(DEFAULTS)
        try:
            with open(CONFIG) as f:
                self.data.update(json.load(f))
        except (OSError, ValueError):
            pass
        if self.data["segundos"] not in CHOICES:
            self.data["segundos"] = 120
        if self.data["tema"] not in THEME_NAMES:
            self.data["tema"] = "auto"

    def __getitem__(self, k):
        return self.data[k]

    def __setitem__(self, k, v):
        self.data[k] = v
        os.makedirs(CONFIG_DIR, exist_ok=True)
        with open(CONFIG, "w") as f:
            json.dump(self.data, f, indent=2)

    @staticmethod
    def autostart():
        return os.path.exists(AUTOSTART)

    @staticmethod
    def set_autostart(on):
        if on:
            os.makedirs(os.path.dirname(AUTOSTART), exist_ok=True)
            exe = shutil.which("keyspa") or os.path.abspath(__file__)
            with open(AUTOSTART, "w") as f:
                f.write("[Desktop Entry]\nType=Application\n"
                        f"Name={NAME}\nIcon={ICON}\n"
                        f"Exec={exe} --oculto\nX-GNOME-Autostart-enabled=true\n")
        elif os.path.exists(AUTOSTART):
            os.remove(AUTOSTART)


def play(name):
    path = SOUNDS + name + ".oga"
    for cmd in (["canberra-gtk-play", "-f", path], ["paplay", path]):
        if shutil.which(cmd[0]):
            subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            return


# ---- sistema de diseño (noamdan.com) -----------------------------------
LIGHT = {"bg": "#dcdcd7", "panel": "#ecece8", "ink": "#000000", "mute": "#3f3f3a",
         "cobalt": "#1f3fe0", "on_cobalt": "#ffffff", "hair": "rgba(0,0,0,0.16)"}
DARK = {"bg": "#141413", "panel": "#1e1e1c", "ink": "#ededE8", "mute": "#bdbdb4",
        "cobalt": "#93a6ff", "on_cobalt": "#000000", "hair": "rgba(255,255,255,0.14)"}
DISPLAY = '"Heebo", "Arial", sans-serif'
MONO = '"IBM Plex Mono", "DejaVu Sans Mono", monospace'
MONO_BOLD = '"IBM Plex Mono", "DejaVu Sans Mono", monospace'

CSS = """
/* ventana: campo de concreto, tinta, esquinas rectas */
.ks-window, .ks-window decoration { border-radius: 0; }
.ks-window { background: @bg; color: @ink; font-family: DISPLAY; font-weight: 500; font-size: 14px; }
.ks-window label { color: @ink; }
.ks-window headerbar {
  background: @bg; background-image: none; box-shadow: none; border-radius: 0;
  border: none; border-bottom: 3px solid @ink; min-height: 52px; padding: 0 8px 0 24px; }
.ks-window headerbar:backdrop { background: @bg; }
.ks-mark { font-family: DISPLAY; font-weight: 900; font-size: 26px; letter-spacing: -1px; color: @ink; }
.ks-kicker { font-family: MONO; font-weight: 500; font-size: 11px; color: @mute; }
.ks-window headerbar button.titlebutton {
  border-radius: 0; border: none; background: none; background-image: none; box-shadow: none;
  color: @ink; min-width: 32px; min-height: 32px; padding: 0; -gtk-icon-shadow: none; }
.ks-window headerbar button.titlebutton:hover { background: @ink; color: @bg; }
.ks-window headerbar button.titlebutton:active { background: @cobalt; color: @on_cobalt; }

/* monolitos: los dos botones grandes */
.ks-window button.ks-slab {
  background: @ink; background-image: none; color: @bg; border: 3px solid @ink;
  border-radius: 0; box-shadow: none; text-shadow: none; padding: 16px 16px 18px 16px;
  outline-color: @cobalt; outline-width: 3px; outline-offset: 3px; }
.ks-window button.ks-slab label { color: @bg; }
.ks-window button.ks-slab:hover, .ks-window button.ks-slab:focus:hover {
  background: @cobalt; border-color: @cobalt; }
.ks-window button.ks-slab:hover label { color: @on_cobalt; }
.ks-window button.ks-slab:active { background: @ink; border-color: @cobalt; }
.ks-window button.ks-slab:active label { color: @bg; }
.ks-slab-kicker { font-family: MONO; font-weight: 500; font-size: 11px; opacity: 0.75; }
.ks-slab-title { font-family: DISPLAY; font-weight: 900; font-size: 26px; letter-spacing: -0.8px; }
.ks-slab-desc { font-family: DISPLAY; font-weight: 500; font-size: 13px; opacity: 0.82; }
.ks-arrow { font-family: MONO_BOLD; font-weight: 700; font-size: 20px; }

/* atajo: chip cobalto */
.ks-chip { background: @cobalt; }
.ks-window .ks-chip label { color: @on_cobalt; font-family: MONO_BOLD; font-weight: 700; font-size: 12px; }
.ks-hint { font-family: MONO; font-size: 12px; color: @mute; }
.ks-window label.ks-hint { color: @mute; }

/* panel de ajustes */
.ks-panel { background: @panel; border: 3px solid @ink; }
.ks-row { border-bottom: 1px solid @hair; padding: 12px 16px; min-height: 32px; }
.ks-row.last { border-bottom: none; }
.ks-row-label { font-weight: 500; font-size: 14px; }
.ks-section { font-family: MONO; font-size: 11px; color: @mute; }
.ks-window label.ks-section, .ks-window label.ks-note { color: @mute; }
.ks-note { font-family: MONO; font-size: 11px; }

.ks-window switch {
  background: @bg; background-image: none; border: 3px solid @ink; border-radius: 0;
  box-shadow: none; min-width: 44px; min-height: 20px; color: transparent; font-size: 0;
  outline-color: @cobalt; }
.ks-window switch:checked { background: @cobalt; border-color: @ink; }
.ks-window switch image { color: transparent; -gtk-icon-source: none; }
.ks-window switch slider {
  background: @ink; background-image: none; border: none; border-radius: 0; box-shadow: none;
  min-width: 20px; min-height: 20px; margin: 0; }
.ks-window switch:checked slider { background: @ink; }
.ks-window switch:hover slider { background: @cobalt; }
.ks-window switch:checked:hover slider { background: @ink; }

.ks-window combobox button, .ks-window combobox button.combo {
  background: @bg; background-image: none; color: @ink; border: 3px solid @ink;
  border-radius: 0; box-shadow: none; text-shadow: none; padding: 4px 8px 4px 12px;
  min-height: 24px; font-family: MONO_BOLD; font-weight: 700; font-size: 12px; }
.ks-window combobox button label, .ks-window combobox arrow { color: @ink; }
.ks-window combobox button:hover { background: @cobalt; border-color: @cobalt; }
.ks-window combobox button:hover label, .ks-window combobox button:hover arrow { color: @on_cobalt; }

/* apariencia: tres botones cuadrados pegados, el elegido en cobalto */
.ks-window button.ks-seg {
  background: @bg; background-image: none; color: @ink; border: 3px solid @ink; border-left-width: 0;
  border-radius: 0; box-shadow: none; text-shadow: none; padding: 4px 10px; min-height: 24px;
  outline-color: @cobalt; outline-width: 3px; outline-offset: 2px; }
.ks-window button.ks-seg.first { border-left-width: 3px; }
.ks-window button.ks-seg label { color: @ink; font-family: MONO_BOLD; font-weight: 700; font-size: 12px; }
.ks-window button.ks-seg:hover { background: @ink; }
.ks-window button.ks-seg:hover label { color: @bg; }
.ks-window button.ks-seg.selected, .ks-window button.ks-seg.selected:hover { background: @cobalt; }
.ks-window button.ks-seg.selected label { color: @on_cobalt; }

/* menús (bandeja y desplegables) */
menu, .menu, .context-menu, .ks-window combobox menu {
  background: @panel; background-image: none; color: @ink; border: 3px solid @ink;
  border-radius: 0; box-shadow: none; padding: 4px 0;
  font-family: MONO; font-weight: 500; font-size: 13px; }
.csd.popup decoration, window.popup decoration { border-radius: 0; box-shadow: none; }
menu menuitem, .menu menuitem { padding: 8px 16px; min-height: 20px; border-radius: 0; color: @ink;
  background: none; text-shadow: none; }
menu menuitem label { color: @ink; }
menu menuitem:hover, .menu menuitem:hover { background: @cobalt; color: @on_cobalt; }
menu menuitem:hover label, menu menuitem:hover arrow,
menu menuitem:hover check, menu menuitem:hover radio { color: @on_cobalt; }
menu menuitem:disabled label { color: @mute; }
menu separator, .menu separator { background: @hair; min-height: 1px; margin: 4px 0; }
menu menuitem check, menu menuitem radio {
  border: 2px solid @ink; border-radius: 0; background: none; background-image: none;
  box-shadow: none; min-width: 12px; min-height: 12px; -gtk-icon-source: none; color: @ink; }
menu menuitem check:checked, menu menuitem radio:checked { background: @cobalt; border-color: @ink; }
menu menuitem:hover check, menu menuitem:hover radio { border-color: @on_cobalt; }
menu arrow { color: @ink; }

/* diálogos de error */
.ks-dialog, .ks-dialog decoration { border-radius: 0; }
.ks-dialog { background: @bg; color: @ink; font-family: DISPLAY; }
.ks-dialog label { color: @ink; }
.ks-dialog button {
  background: @ink; background-image: none; color: @bg; border: 3px solid @ink; border-radius: 0;
  box-shadow: none; text-shadow: none; font-family: MONO_BOLD; font-weight: 700; padding: 8px 16px; }
.ks-dialog button label { color: @bg; }
.ks-dialog button:hover { background: @cobalt; border-color: @cobalt; }
.ks-dialog button:hover label { color: @on_cobalt; }

/* cortina: negro puro, Heebo 900, Control + U en cobalto */
.ks-curtain { background: #000000; }
.ks-curtain label { color: #dcdcd7; font-family: DISPLAY; }
.ks-curtain .ks-c-kicker { font-family: MONO; font-weight: 500; font-size: 15px; color: rgba(220,220,215,0.7); }
.ks-curtain .ks-c-title { font-family: DISPLAY; font-weight: 900; font-size: 112px; letter-spacing: -5px; }
.ks-curtain .ks-c-sub { font-weight: 500; font-size: 26px; color: rgba(220,220,215,0.85); }
.ks-curtain .ks-c-chip { background: #1f3fe0; }
.ks-curtain .ks-c-chip label { color: #ffffff; font-family: MONO_BOLD; font-weight: 700; font-size: 26px; }
.ks-curtain .ks-c-chord { font-family: MONO; font-weight: 500; font-size: 20px; }
.ks-curtain .ks-c-count { font-family: MONO_BOLD; font-weight: 700; font-size: 72px; letter-spacing: -2px; }
.ks-curtain .ks-c-countlab { font-family: MONO; font-weight: 500; font-size: 15px; color: rgba(220,220,215,0.7); }
.ks-curtain .ks-c-note { font-family: MONO; font-weight: 500; font-size: 13px; color: rgba(220,220,215,0.5); }
.ks-curtain .ks-c-rule { background: #dcdcd7; min-height: 3px; }
.ks-curtain button {
  background: none; background-image: none; color: #dcdcd7; border: 3px solid #dcdcd7; border-radius: 0;
  box-shadow: none; text-shadow: none; padding: 12px 24px; font-family: MONO_BOLD; font-weight: 700; font-size: 16px; }
.ks-curtain button label { color: #dcdcd7; font-family: MONO_BOLD; }
.ks-curtain button:hover { background: #1f3fe0; border-color: #1f3fe0; }
.ks-curtain button:hover label { color: #ffffff; }
"""


def gsetting(schema, key):
    src = Gio.SettingsSchemaSource.get_default()
    if src is None or src.lookup(schema, True) is None:
        return None
    s = Gio.Settings.new(schema)
    return s.get_value(key).unpack() if key in s.list_keys() else None


def prefers_dark(tema="auto"):
    """Oscuro o claro: KEYSPA_THEME (para capturas) > ajuste «Apariencia» > sistema."""
    forced = os.environ.get("KEYSPA_THEME", "").lower()
    if forced in ("light", "dark", "claro", "oscuro"):
        return forced in ("dark", "oscuro")
    if tema in ("claro", "oscuro"):
        return tema == "oscuro"
    st = Gtk.Settings.get_default()
    if st is not None and (st.props.gtk_application_prefer_dark_theme
                           or "dark" in (st.props.gtk_theme_name or "").lower()):
        return True
    for schema in ("org.x.apps.portal", "org.gnome.desktop.interface"):
        try:
            if gsetting(schema, "color-scheme") == "prefer-dark":
                return True
        except GLib.Error:
            pass
    return False


def build_css(dark):
    tokens = DARK if dark else LIGHT
    defs = "".join(f"@define-color {k} {v};\n" for k, v in tokens.items())
    css = (CSS.replace("MONO_BOLD", MONO_BOLD).replace("MONO", MONO)
           .replace("DISPLAY", DISPLAY))
    return (defs + css).encode()


def chip(text, cls="ks-chip", pad=8):
    """Etiqueta con fondo (los Gtk.Label no pintan fondo: va dentro de una caja)."""
    lab = Gtk.Label(label=text)
    lab.set_margin_start(pad)
    lab.set_margin_end(pad)
    lab.set_margin_top(pad // 2)
    lab.set_margin_bottom(pad // 2)
    box = Gtk.Box()
    box.get_style_context().add_class(cls)
    box.pack_start(lab, False, False, 0)
    box.set_halign(Gtk.Align.START)
    box.set_valign(Gtk.Align.CENTER)
    return box


def styled(text, cls, xalign=0.0, **kw):
    lab = Gtk.Label(label=text, xalign=xalign, **kw)
    for c in cls.split():
        lab.get_style_context().add_class(c)
    return lab


class Overlay:
    """Cortina negra a pantalla completa en todos los monitores."""

    def __init__(self, on_unlock):
        self.on_unlock = on_unlock
        self.windows = []
        self.counts = []

    def show(self, pointer_locked, seconds_left):
        self.hide()
        display = Gdk.Display.get_default()
        for i in range(display.get_n_monitors()):
            geo = display.get_monitor(i).get_geometry()
            w = Gtk.Window(type=Gtk.WindowType.POPUP)
            w.get_style_context().add_class("ks-curtain")
            w.move(geo.x, geo.y)
            w.set_default_size(geo.width, geo.height)
            w.resize(geo.width, geo.height)
            w.set_keep_above(True)
            w.add(self._content(pointer_locked))
            w.show_all()
            self.windows.append(w)
        self.update(seconds_left)

    def update(self, secs):
        text = f"{secs // 60}:{secs % 60:02d}"
        for lab in self.counts:
            lab.set_text(text)

    def hide(self):
        for w in self.windows:
            w.destroy()
        self.windows, self.counts = [], []

    def _content(self, pointer_locked):
        col = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=0)
        col.set_halign(Gtk.Align.CENTER)
        col.set_valign(Gtk.Align.CENTER)
        col.set_size_request(880, -1)

        top = Gtk.Box(spacing=16)
        img = Gtk.Image.new_from_icon_name(ICON, Gtk.IconSize.DIALOG)
        img.set_pixel_size(72)
        top.pack_start(img, False, False, 0)
        top.pack_start(styled("KEYSPA — MODO LIMPIEZA", "ks-c-kicker"), False, False, 0)
        col.pack_start(top, False, False, 0)

        title = styled("", "ks-c-title")
        text = "Teclado y mouse\nbloqueados." if pointer_locked else "Teclado\nbloqueado."
        # interlineado apretado como en noamdan.com (GTK 3 no tiene line-height en CSS)
        title.set_markup(f'<span line_height="0.72">{GLib.markup_escape_text(text)}</span>')
        title.set_margin_top(32)
        col.pack_start(title, False, False, 0)
        sub = styled("Ya puedes limpiar tranquilo: nada de lo que toques llega a la compu.",
                     "ks-c-sub", wrap=True, max_width_chars=48)
        sub.set_margin_top(16)
        col.pack_start(sub, False, False, 0)

        rule = Gtk.Box()
        rule.get_style_context().add_class("ks-c-rule")
        rule.set_margin_top(48)
        rule.set_margin_bottom(32)
        col.pack_start(rule, False, False, 0)

        row = Gtk.Box(spacing=48)
        left = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=16)
        left.pack_start(styled("PARA DESBLOQUEAR", "ks-c-countlab"), False, False, 0)
        keys = Gtk.Box(spacing=16)
        keys.pack_start(chip("CTRL + U", "ks-c-chip", 16), False, False, 0)
        keys.pack_start(styled("en cualquier momento", "ks-c-chord"), False, False, 0)
        left.pack_start(keys, False, False, 0)
        if not pointer_locked:
            btn = Gtk.Button(label="DESBLOQUEAR")
            btn.set_halign(Gtk.Align.START)
            btn.set_margin_top(8)
            btn.connect("clicked", lambda *_: self.on_unlock())
            left.pack_start(btn, False, False, 0)
        row.pack_start(left, True, True, 0)

        right = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=4)
        right.pack_start(styled("SE DESBLOQUEA SOLO EN", "ks-c-countlab", xalign=1.0),
                         False, False, 0)
        count = styled("", "ks-c-count", xalign=1.0)
        self.counts.append(count)
        right.pack_start(count, False, False, 0)
        row.pack_end(right, False, False, 0)
        col.pack_start(row, False, False, 0)

        note = styled("Ningún programa recibe lo que se teclea mientras tanto.", "ks-c-note")
        note.set_margin_top(48)
        col.pack_start(note, False, False, 0)
        return col


class App(Gtk.Application):
    def __init__(self):
        super().__init__(application_id=APP_ID,
                         flags=Gio.ApplicationFlags.HANDLES_COMMAND_LINE)
        self.settings = Settings()
        self.window = None
        self.tray = None
        self.proc = None
        self.pointer_locked = False
        self.deadline = 0
        self.tick_id = 0
        self.overlay = Overlay(self.unlock)
        self.updating_menu = False
        self.locked_once = False
        self.css = None
        self.dark = None
        self.watched = []

    # ---- ciclo de vida -------------------------------------------------
    def do_startup(self):
        Gtk.Application.do_startup(self)
        self.css = Gtk.CssProvider()
        Gtk.StyleContext.add_provider_for_screen(
            Gdk.Screen.get_default(), self.css, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION)
        self.apply_theme()
        self.watch_system_theme()
        if os.path.isdir(os.path.join(HERE, "data")):      # ejecutando desde el código
            Gtk.IconTheme.get_default().append_search_path(os.path.join(HERE, "data"))
        Gtk.Window.set_default_icon_name(ICON)
        self.hold()                                          # sigue viva en la bandeja
        self.build_tray()

    # ---- apariencia ----------------------------------------------------
    def apply_theme(self):
        """Carga los colores claros u oscuros; GTK repinta todo al instante."""
        dark = prefers_dark(self.settings["tema"])
        if dark != self.dark:
            self.dark = dark
            self.css.load_from_data(build_css(dark))

    def watch_system_theme(self):
        """En «Automático», sigue los cambios del tema del sistema sin reiniciar."""
        st = Gtk.Settings.get_default()
        if st is not None:
            for prop in ("gtk-theme-name", "gtk-application-prefer-dark-theme"):
                st.connect("notify::" + prop, lambda *_: self.apply_theme())
        src = Gio.SettingsSchemaSource.get_default()
        for schema in ("org.x.apps.portal", "org.gnome.desktop.interface"):
            if src is None or src.lookup(schema, True) is None:
                continue
            s = Gio.Settings.new(schema)
            if "color-scheme" in s.list_keys():
                s.connect("changed::color-scheme", lambda *_: self.apply_theme())
                self.watched.append(s)

    def set_theme(self, tema):
        self.settings["tema"] = tema
        self.apply_theme()
        self.sync_window()

    def do_command_line(self, cmdline):
        args = cmdline.get_arguments()[1:]
        if "--teclado" in args:
            self.lock(False)
        elif "--todo" in args:
            self.lock(True)
        elif "--oculto" not in args or self.tray is None:
            self.show_window()
        return 0

    def do_shutdown(self):
        self.release_helper()
        Gtk.Application.do_shutdown(self)

    # ---- bandeja -------------------------------------------------------
    def build_tray(self):
        if XApp is None:
            return
        self.tray = XApp.StatusIcon()
        self.tray.set_name("keyspa")
        self.tray.set_icon_name(ICON)
        self.tray.set_tooltip_text(NAME)
        self.menu = Gtk.Menu()
        self.tray.set_primary_menu(self.menu)
        self.tray.set_secondary_menu(self.menu)
        self.menu.connect("show", lambda *_: self.fill_menu())
        self.fill_menu()

    def fill_menu(self):
        self.updating_menu = True
        for child in self.menu.get_children():
            self.menu.remove(child)

        def add(item):
            self.menu.append(item)
            return item

        if self.proc:
            add(Gtk.MenuItem(label="Desbloquear")).connect("activate", lambda *_: self.unlock())
        else:
            add(Gtk.MenuItem(label="Limpiar teclado")).connect(
                "activate", lambda *_: self.lock(False))
            add(Gtk.MenuItem(label="Limpiar teclado y mouse")).connect(
                "activate", lambda *_: self.lock(True))
            add(Gtk.SeparatorMenuItem())
            sub = Gtk.Menu()
            group = None
            for s in CHOICES:
                it = Gtk.RadioMenuItem.new_with_label_from_widget(group, label_for(s))
                group = group or it
                it.set_active(s == self.settings["segundos"])
                it.connect("toggled", self.on_timer_item, s)
                sub.append(it)
            t = add(Gtk.MenuItem(label=f"Desbloqueo automático: {label_for(self.settings['segundos'])}"))
            t.set_submenu(sub)
            for key, text in (("multimedia", "Bloquear volumen, brillo y multimedia"),
                              ("sonidos", "Sonidos")):
                c = add(Gtk.CheckMenuItem(label=text))
                c.set_active(self.settings[key])
                c.connect("toggled", self.on_check_item, key)
            c = add(Gtk.CheckMenuItem(label="Abrir al iniciar sesión"))
            c.set_active(Settings.autostart())
            c.connect("toggled", lambda it: self.set_autostart(it.get_active()))
            sub = Gtk.Menu()
            group = None
            for key, text, _short in THEMES:
                it = Gtk.RadioMenuItem.new_with_label_from_widget(group, text)
                group = group or it
                it.set_active(key == self.settings["tema"])
                it.connect("toggled", self.on_theme_item, key)
                sub.append(it)
            a = add(Gtk.MenuItem(label=f"Apariencia: {THEME_NAMES[self.settings['tema']]}"))
            a.set_submenu(sub)
            add(Gtk.SeparatorMenuItem())
            add(Gtk.MenuItem(label="Abrir ventana")).connect("activate", lambda *_: self.show_window())
            add(Gtk.MenuItem(label="Salir")).connect("activate", lambda *_: self.quit())
        self.menu.show_all()
        self.updating_menu = False

    def on_timer_item(self, item, secs):
        if item.get_active() and not self.updating_menu:
            self.set_seconds(secs)

    def on_theme_item(self, item, tema):
        if item.get_active() and not self.updating_menu:
            self.set_theme(tema)

    def on_check_item(self, item, key):
        if not self.updating_menu:
            self.set_setting(key, item.get_active())

    # ---- ajustes (compartidos entre ventana y bandeja) -----------------
    def set_seconds(self, secs):
        self.settings["segundos"] = secs
        self.sync_window()

    def set_setting(self, key, value):
        self.settings[key] = value
        self.sync_window()

    def set_autostart(self, on):
        if self.updating_menu:
            return
        Settings.set_autostart(on)
        self.sync_window()

    # ---- ventana -------------------------------------------------------
    def show_window(self):
        if self.window is None:
            self.build_window()
        self.sync_window()
        self.window.present()

    def build_window(self):
        w = Gtk.ApplicationWindow(application=self, title=NAME)
        w.get_style_context().add_class("ks-window")
        w.set_resizable(False)
        w.connect("delete-event", self.on_close)
        hb = Gtk.HeaderBar()
        hb.set_show_close_button(True)
        hb.set_decoration_layout(":close")
        brand = Gtk.Box(spacing=16)
        brand.pack_start(styled(NAME, "ks-mark"), False, False, 0)
        kicker = styled("LIMPIEZA DE TECLADO", "ks-kicker")
        kicker.set_valign(Gtk.Align.CENTER)
        kicker.set_margin_top(4)
        brand.pack_start(kicker, False, False, 0)
        hb.pack_start(brand)
        hb.set_custom_title(Gtk.Box())
        hb.show_all()
        w.set_titlebar(hb)

        box = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=0)
        box.set_margin_start(24)
        box.set_margin_end(24)
        box.set_margin_top(24)
        box.set_margin_bottom(24)
        box.set_size_request(440, -1)
        w.add(box)
        box.pack_start(styled("01 — ELIGE QUÉ BLOQUEAR", "ks-section"), False, False, 0)
        slabs = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=8)
        slabs.set_margin_top(8)
        box.pack_start(slabs, False, False, 0)
        for pointer, num, title, desc in (
                (False, "A / SOLO TECLADO", "Limpiar teclado",
                 "El mouse sigue funcionando y aparece un botón\n«Desbloquear» en pantalla."),
                (True, "B / TECLADO + MOUSE", "Limpiar teclado y mouse",
                 "Bloquea todo: teclas, clics, movimiento y rueda.")):
            btn = Gtk.Button()
            btn.get_style_context().add_class("ks-slab")
            col = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=4)
            head = Gtk.Box()
            head.pack_start(styled(num, "ks-slab-kicker"), True, True, 0)
            head.pack_end(styled("→", "ks-arrow", xalign=1.0), False, False, 0)
            col.pack_start(head, False, False, 0)
            t = styled(title, "ks-slab-title")
            t.set_margin_top(12)
            col.pack_start(t, False, False, 0)
            col.pack_start(styled(desc, "ks-slab-desc"), False, False, 0)
            btn.add(col)
            btn.connect("clicked", lambda _b, p=pointer: self.lock(p))
            slabs.pack_start(btn, False, False, 0)

        hint = Gtk.Box(spacing=8)
        hint.set_margin_top(16)
        hint.pack_start(styled("Para desbloquear", "ks-hint"), False, False, 0)
        hint.pack_start(chip("CTRL + U"), False, False, 0)
        hint.pack_start(styled("o espera al temporizador.", "ks-hint"), False, False, 0)
        box.pack_start(hint, False, False, 0)

        sec = styled("02 — AJUSTES", "ks-section")
        sec.set_margin_top(32)
        box.pack_start(sec, False, False, 0)
        panel = Gtk.Box(orientation=Gtk.Orientation.VERTICAL)
        panel.get_style_context().add_class("ks-panel")
        panel.set_margin_top(8)
        box.pack_start(panel, False, False, 0)

        def row(text, widget, last=False):
            r = Gtk.Box(spacing=16)
            r.get_style_context().add_class("ks-row")
            if last:
                r.get_style_context().add_class("last")
            lab = styled(text, "ks-row-label")
            lab.set_valign(Gtk.Align.CENTER)
            r.pack_start(lab, True, True, 0)
            widget.set_valign(Gtk.Align.CENTER)
            r.pack_end(widget, False, False, 0)
            panel.pack_start(r, False, False, 0)

        self.w_timer = Gtk.ComboBoxText()
        for s in CHOICES:
            self.w_timer.append(str(s), label_for(s).upper())
        self.w_timer.connect("changed", lambda c: not self.updating_menu
                             and self.set_seconds(int(c.get_active_id())))
        row("Desbloqueo automático", self.w_timer)
        self.w_switches = {}
        items = (("multimedia", "Bloquear volumen, brillo y multimedia"),
                 ("sonidos", "Sonidos"),
                 ("autostart", "Abrir al iniciar sesión"))
        for key, text in items:
            sw = Gtk.Switch()
            sw.connect("notify::active", self.on_switch, key)
            row(text, sw)
            self.w_switches[key] = sw

        seg = Gtk.Box()
        self.w_theme = {}
        for i, (key, text, short) in enumerate(THEMES):
            b = Gtk.Button(label=short)
            b.get_style_context().add_class("ks-seg")
            if i == 0:
                b.get_style_context().add_class("first")
            b.set_tooltip_text(text)
            b.connect("clicked", lambda _b, k=key: self.set_theme(k))
            seg.pack_start(b, False, False, 0)
            self.w_theme[key] = b
        row("Apariencia", seg, last=True)

        foot = ("Al cerrar esta ventana KeySpa queda en la bandeja, junto al reloj.\n"
                if self.tray is not None else "")
        note = styled(foot + "Basado en keylock (MIT) de kfv.", "ks-note",
                      wrap=True, max_width_chars=60)
        note.set_margin_top(16)
        box.pack_start(note, False, False, 0)
        box.show_all()
        self.window = w

    def on_switch(self, sw, _pspec, key):
        if self.updating_menu:
            return
        if key == "autostart":
            self.set_autostart(sw.get_active())
        else:
            self.set_setting(key, sw.get_active())

    def sync_window(self):
        if self.window is None:
            return
        self.updating_menu = True
        self.w_timer.set_active_id(str(self.settings["segundos"]))
        self.w_switches["multimedia"].set_active(self.settings["multimedia"])
        self.w_switches["sonidos"].set_active(self.settings["sonidos"])
        self.w_switches["autostart"].set_active(Settings.autostart())
        for key, b in self.w_theme.items():
            ctx = b.get_style_context()
            if key == self.settings["tema"]:
                ctx.add_class("selected")
            else:
                ctx.remove_class("selected")
        self.updating_menu = False

    def on_close(self, *_):
        if self.tray is None:
            self.quit()
            return False
        self.window.hide()
        return True

    # ---- bloqueo -------------------------------------------------------
    def lock(self, pointer):
        if self.proc:
            return
        if not os.path.exists(HELPER):
            self.error("Falta el componente que bloquea el teclado.",
                       f"No se encontró {HELPER}. Reinstala KeySpa.")
            return
        cmd = ["pkexec", HELPER, "bloquear", "--segundos", str(self.settings["segundos"])]
        if pointer:
            cmd.append("--puntero")
        if not self.settings["multimedia"]:
            cmd.append("--sin-multimedia")
        self.pointer_locked = pointer
        if self.window:
            self.window.hide()
        try:
            self.proc = subprocess.Popen(cmd, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                         stderr=subprocess.PIPE, text=True, bufsize=1)
        except OSError as e:
            self.proc = None
            self.error("No se pudo bloquear el teclado.", str(e))
            return
        self.locked_once = False
        GLib.io_add_watch(self.proc.stdout, GLib.PRIORITY_DEFAULT,
                          GLib.IO_IN | GLib.IO_HUP | GLib.IO_ERR, self.on_helper_output)
        self.refresh_tray()

    def on_helper_output(self, stream, cond):
        line = stream.readline() if cond & GLib.IO_IN else ""
        if line.startswith("bloqueado"):
            parts = line.split()
            secs = int(parts[2]) if len(parts) > 2 else self.settings["segundos"]
            self.locked_once = True
            self.deadline = time.monotonic() + secs
            self.overlay.show(self.pointer_locked, secs)
            self.tick_id = GLib.timeout_add(250, self.tick)
            if self.settings["sonidos"]:
                play("device-added")
            return True
        if line.startswith("desbloqueado") or not line:
            reason = line.split()[1] if len(line.split()) > 1 else ""
            self.finish(reason)
            return False
        return True

    def tick(self):
        left = max(0, int(round(self.deadline - time.monotonic())))
        self.overlay.update(left)
        return True

    def unlock(self):
        if self.proc and self.proc.poll() is None:
            try:
                self.proc.stdin.write("desbloquear\n")
                self.proc.stdin.flush()
            except OSError:
                pass

    def release_helper(self):
        if self.proc:
            self.close_stdin(self.proc)

    def finish(self, reason):
        proc, self.proc = self.proc, None
        if self.tick_id:
            GLib.source_remove(self.tick_id)
            self.tick_id = 0
        self.overlay.hide()
        code = None
        err = ""
        if proc:
            self.close_stdin(proc)
            try:
                code = proc.wait(timeout=3)
            except subprocess.TimeoutExpired:
                pass
            err = (proc.stderr.read() or "").strip() if proc.stderr else ""
        if self.locked_once:
            if self.settings["sonidos"]:
                play("complete")
        elif code in (126, 127):
            pass                            # canceló la contraseña: no molestar
        elif reason == "sin-dispositivos":
            self.error("No se encontró ningún teclado para bloquear.")
        else:
            self.error("No se pudo bloquear el teclado.", err)
        self.refresh_tray()

    @staticmethod
    def close_stdin(proc):
        try:
            proc.stdin.close()          # el helper suelta todo al cerrarse stdin
        except OSError:
            pass

    def refresh_tray(self):
        if self.tray is not None:
            self.tray.set_tooltip_text(f"{NAME}: bloqueado" if self.proc else NAME)
            self.fill_menu()

    def error(self, title, detail=""):
        d = Gtk.MessageDialog(transient_for=self.window, modal=True,
                              message_type=Gtk.MessageType.ERROR,
                              buttons=Gtk.ButtonsType.OK, text=title)
        d.get_style_context().add_class("ks-dialog")
        if detail:
            d.format_secondary_text(detail)
        d.run()
        d.destroy()


if __name__ == "__main__":
    register_fonts()
    GLib.set_prgname("keyspa")
    GLib.set_application_name(NAME)
    migrate_old_install()
    sys.exit(App().run(sys.argv))
