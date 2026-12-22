#!/usr/bin/python3
"""Keyboard Cleaner para Linux: bloquea el teclado (y si quieres el mouse)
para limpiarlo sin escribir nada por accidente.

La app vive en la bandeja del sistema y tiene una ventana pequeña. El bloqueo
real lo hace kc-helper (como root vía pkexec) con EVIOCGRAB; esta app solo
muestra la cortina negra, la cuenta regresiva y le avisa al helper cuándo
soltar.
"""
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

APP_ID = "io.github.danielcamposlozada.KeyboardCleaner"
NAME = "Keyboard Cleaner"
ICON = "keyboard-cleaner"
HERE = os.path.dirname(os.path.realpath(__file__))
HELPER = next((p for p in ("/usr/lib/keyboard-cleaner/kc-helper",
                           os.path.join(HERE, "kc-helper")) if os.path.exists(p)),
              "/usr/lib/keyboard-cleaner/kc-helper")
CONFIG_DIR = os.path.join(GLib.get_user_config_dir(), "keyboard-cleaner")
CONFIG = os.path.join(CONFIG_DIR, "ajustes.json")
AUTOSTART = os.path.join(GLib.get_user_config_dir(), "autostart",
                         "keyboard-cleaner.desktop")
SOUNDS = "/usr/share/sounds/freedesktop/stereo/"

# No existe «nunca»: el temporizador es la red de seguridad.
CHOICES = [30, 60, 120, 300, 600]
DEFAULTS = {"segundos": 120, "multimedia": True, "sonidos": True}


def label_for(s):
    return f"{s} segundos" if s < 60 else ("1 minuto" if s == 60 else f"{s // 60} minutos")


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
            exe = shutil.which("keyboard-cleaner") or os.path.abspath(__file__)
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


CSS = b"""
.kc-curtain label { color: white; }
.kc-curtain .kc-title { font-size: 40px; font-weight: 600; }
.kc-curtain .kc-sub { font-size: 22px; color: rgba(255,255,255,0.8); }
.kc-curtain .kc-chord { font-size: 26px; font-weight: 500; color: #3fd0c9; }
.kc-curtain .kc-count { font-size: 18px; color: rgba(255,255,255,0.6); font-feature-settings: "tnum"; }
.kc-curtain .kc-note { font-size: 13px; color: rgba(255,255,255,0.4); }
.kc-curtain button { font-size: 16px; padding: 8px 28px; }
.kc-big { padding: 14px; }
.kc-big-title { font-size: 16px; font-weight: 600; }
.kc-dim { opacity: 0.7; }
"""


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
            screen = w.get_screen()
            visual = screen.get_rgba_visual()
            alpha = bool(visual and screen.is_composited())
            if alpha:
                w.set_visual(visual)
            w.set_app_paintable(True)
            w.connect("draw", self._paint, 0.92 if alpha else 1.0)
            w.get_style_context().add_class("kc-curtain")
            w.move(geo.x, geo.y)
            w.set_default_size(geo.width, geo.height)
            w.resize(geo.width, geo.height)
            w.set_keep_above(True)
            w.add(self._content(pointer_locked))
            w.show_all()
            self.windows.append(w)
        self.update(seconds_left)

    @staticmethod
    def _paint(_w, cr, alpha):
        import cairo
        cr.set_source_rgba(0, 0, 0, alpha)
        cr.set_operator(cairo.OPERATOR_SOURCE)
        cr.paint()
        cr.set_operator(cairo.OPERATOR_OVER)
        return False

    def update(self, secs):
        text = f"Se desbloquea solo en {secs // 60}:{secs % 60:02d}"
        for lab in self.counts:
            lab.set_text(text)

    def hide(self):
        for w in self.windows:
            w.destroy()
        self.windows, self.counts = [], []

    def _label(self, text, cls):
        lab = Gtk.Label(label=text)
        lab.get_style_context().add_class(cls)
        lab.set_justify(Gtk.Justification.CENTER)
        return lab

    def _content(self, pointer_locked):
        box = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=12)
        box.set_halign(Gtk.Align.CENTER)
        box.set_valign(Gtk.Align.CENTER)
        img = Gtk.Image.new_from_icon_name(ICON, Gtk.IconSize.DIALOG)
        img.set_pixel_size(160)
        box.pack_start(img, False, False, 0)
        box.pack_start(self._label("Teclado y mouse bloqueados" if pointer_locked
                                   else "Teclado bloqueado", "kc-title"), False, False, 0)
        box.pack_start(self._label("Ya puedes limpiar tranquilo ✨", "kc-sub"), False, False, 0)
        chord = self._label("Control + U  para desbloquear", "kc-chord")
        chord.set_margin_top(18)
        box.pack_start(chord, False, False, 0)
        count = self._label("", "kc-count")
        self.counts.append(count)
        box.pack_start(count, False, False, 0)
        if not pointer_locked:
            btn = Gtk.Button(label="Desbloquear")
            btn.set_halign(Gtk.Align.CENTER)
            btn.set_margin_top(8)
            btn.connect("clicked", lambda *_: self.on_unlock())
            box.pack_start(btn, False, False, 0)
        note = self._label("Ningún programa recibe lo que se teclea mientras tanto.", "kc-note")
        note.set_margin_top(30)
        box.pack_start(note, False, False, 0)
        return box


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

    # ---- ciclo de vida -------------------------------------------------
    def do_startup(self):
        Gtk.Application.do_startup(self)
        prov = Gtk.CssProvider()
        prov.load_from_data(CSS)
        Gtk.StyleContext.add_provider_for_screen(
            Gdk.Screen.get_default(), prov, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION)
        if os.path.isdir(os.path.join(HERE, "data")):      # ejecutando desde el código
            Gtk.IconTheme.get_default().append_search_path(os.path.join(HERE, "data"))
        Gtk.Window.set_default_icon_name(ICON)
        self.hold()                                          # sigue viva en la bandeja
        self.build_tray()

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
        self.tray.set_name("keyboard-cleaner")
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
            add(Gtk.SeparatorMenuItem())
            add(Gtk.MenuItem(label="Abrir ventana")).connect("activate", lambda *_: self.show_window())
            add(Gtk.MenuItem(label="Salir")).connect("activate", lambda *_: self.quit())
        self.menu.show_all()
        self.updating_menu = False

    def on_timer_item(self, item, secs):
        if item.get_active() and not self.updating_menu:
            self.set_seconds(secs)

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
        w.set_resizable(False)
        w.set_border_width(18)
        w.connect("delete-event", self.on_close)
        hb = Gtk.HeaderBar(title=NAME, subtitle="Limpia el teclado sin escribir nada")
        hb.set_show_close_button(True)
        w.set_titlebar(hb)

        box = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=12)
        w.add(box)
        for pointer, title, desc, icon in (
                (False, "Limpiar teclado", "El mouse sigue funcionando y aparece un\n"
                 "botón «Desbloquear» en pantalla.", "input-keyboard"),
                (True, "Limpiar teclado y mouse", "Bloquea todo: teclas, clics, movimiento\n"
                 "y rueda.", "input-mouse")):
            btn = Gtk.Button()
            btn.get_style_context().add_class("kc-big")
            row = Gtk.Box(spacing=14)
            img = Gtk.Image.new_from_icon_name(icon, Gtk.IconSize.DIALOG)
            row.pack_start(img, False, False, 0)
            col = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=2)
            t = Gtk.Label(label=title, xalign=0)
            t.get_style_context().add_class("kc-big-title")
            d = Gtk.Label(label=desc, xalign=0)
            d.get_style_context().add_class("kc-dim")
            col.pack_start(t, False, False, 0)
            col.pack_start(d, False, False, 0)
            row.pack_start(col, True, True, 0)
            btn.add(row)
            btn.connect("clicked", lambda _b, p=pointer: self.lock(p))
            box.pack_start(btn, False, False, 0)

        hint = Gtk.Label(xalign=0)
        hint.set_markup("Para desbloquear: <b>Control + U</b>, o espera al temporizador.")
        hint.set_margin_top(4)
        box.pack_start(hint, False, False, 0)
        box.pack_start(Gtk.Separator(), False, False, 6)

        grid = Gtk.Grid(column_spacing=12, row_spacing=10)
        box.pack_start(grid, False, False, 0)
        grid.attach(Gtk.Label(label="Desbloqueo automático", xalign=0, hexpand=True), 0, 0, 1, 1)
        self.w_timer = Gtk.ComboBoxText()
        for s in CHOICES:
            self.w_timer.append(str(s), label_for(s))
        self.w_timer.connect("changed", lambda c: not self.updating_menu
                             and self.set_seconds(int(c.get_active_id())))
        grid.attach(self.w_timer, 1, 0, 1, 1)
        self.w_switches = {}
        for i, (key, text) in enumerate((("multimedia", "Bloquear volumen, brillo y multimedia"),
                                         ("sonidos", "Sonidos"),
                                         ("autostart", "Abrir al iniciar sesión")), start=1):
            grid.attach(Gtk.Label(label=text, xalign=0), 0, i, 1, 1)
            sw = Gtk.Switch(halign=Gtk.Align.END)
            sw.connect("notify::active", self.on_switch, key)
            grid.attach(sw, 1, i, 1, 1)
            self.w_switches[key] = sw
        if self.tray is not None:
            note = Gtk.Label(xalign=0, wrap=True, max_width_chars=48)
            note.set_markup("<small>Al cerrar esta ventana la app queda en la bandeja, "
                            "junto al reloj.</small>")
            note.get_style_context().add_class("kc-dim")
            note.set_margin_top(6)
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
                       f"No se encontró {HELPER}. Reinstala Keyboard Cleaner.")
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
        if detail:
            d.format_secondary_text(detail)
        d.run()
        d.destroy()


if __name__ == "__main__":
    sys.exit(App().run(sys.argv))
