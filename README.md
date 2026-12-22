# Keyboard Cleaner

App de barra de menús para macOS (y ahora también para Linux) que bloquea el teclado (y, si quieres, el
trackpad) para que puedas limpiarlo sin escribir nada por accidente.

Fork de [kfv/keylock](https://github.com/kfv/keylock) (MIT): conserva su
herramienta de línea de comandos y le suma una app nativa.

## Funciones

- Ícono en la barra de menús, sin ventana ni ícono en el Dock mientras corre.
- **Limpiar teclado**: bloquea solo el teclado; el trackpad sigue funcionando y
  hay un botón «Desbloquear» en pantalla.
- **Limpiar teclado y trackpad**: bloquea todo, incluidos clics, movimiento y scroll.
- Pantalla oscura a pantalla completa en todos los monitores, con cuenta regresiva
  (y fondo negro para ver mejor el polvo).
- Desbloqueo con **Control + U**, o automático a los 30 s, 1, 2, 5 o 10 min.
  No existe la opción «nunca»: el temporizador es la red de seguridad.
- Bloquea también brillo, volumen y teclas multimedia (opcional).
- Sonidos al bloquear y al desbloquear (opcional).
- Opción para abrir al iniciar sesión.
- Si vuelves a abrir la app desde el Dock o Spotlight, despliega su menú.

> El botón de encendido / Touch ID no se puede bloquear por software.

## Descargar

1. Baja `Keyboard-Cleaner-X.Y.Z.zip` de
   [Releases](https://github.com/danielcamposlozada/keyboard-cleaner/releases/latest),
   descomprímelo y mueve **Keyboard Cleaner** a **Aplicaciones**.
2. La app no está notarizada por Apple, así que la primera vez macOS la bloquea.
   Intenta abrirla una vez, ve a **Ajustes del Sistema → Privacidad y seguridad**,
   baja hasta el aviso sobre «Keyboard Cleaner» y pulsa **Abrir igualmente**.
   (O en Terminal: `xattr -dr com.apple.quarantine "/Applications/Keyboard Cleaner.app"`.)
3. Da el permiso de **Accesibilidad** cuando lo pida.

Funciona en macOS 14 o superior, con Apple Silicon e Intel.

## Compilar e instalar desde el código

```sh
make install-app      # compila, firma e instala en /Applications
```

La primera vez, macOS pide permiso: **Ajustes del Sistema → Privacidad y
seguridad → Accesibilidad → Keyboard Cleaner**.

`scripts/bundle.sh` firma con la primera identidad «Apple Development» que
encuentra (así el permiso se mantiene entre compilaciones). Si no hay ninguna,
firma ad-hoc; en ese caso puede que tengas que volver a dar el permiso después
de cada compilación. Puedes forzar una identidad con `SIGN_IDENTITY=...`.

`make release` genera el zip público: binario universal y firma ad-hoc.

## Linux

Versión nativa para Linux (probada en Linux Mint 22 con Cinnamon), en la
carpeta [`linux/`](linux/). Hace lo mismo que la de Mac:

- Ícono en la bandeja del sistema y una ventana pequeña con dos botones grandes.
- **Limpiar teclado** (el mouse sigue funcionando y hay botón «Desbloquear») o
  **Limpiar teclado y mouse**.
- Cortina oscura en todos los monitores con cuenta regresiva.
- Desbloqueo con **Control + U**, o automático a los 30 s, 1, 2, 5 o 10 min.
- Bloquea también volumen, brillo, teclas multimedia y el botón de encendido
  (opcional), y hasta el cambio de consola con Ctrl + Alt + F1…F6.
- Sonidos opcionales y opción para abrir al iniciar sesión.

### Instalar

Baja `keyboard-cleaner_X.Y.Z_all.deb` de
[Releases](https://github.com/danielcamposlozada/keyboard-cleaner/releases/latest)
y ábrelo con doble clic (o `sudo apt install ./keyboard-cleaner_*.deb`).
Aparece en el menú como **Keyboard Cleaner**.

### Cómo funciona

El bloqueo lo hace un pequeño ayudante (`kc-helper`) que corre como root a
través de `pkexec` y «agarra» los teclados con `EVIOCGRAB`, de modo que ningún
programa recibe sus teclas. La regla de polkit que instala el paquete permite
usarlo sin contraseña al usuario sentado frente a la máquina. El ayudante suelta
todo cuando detecta Control + U, cuando vence el tiempo (máximo 10 min, lo
controla él mismo) o cuando la app se cierra por cualquier motivo.

### Compilar el paquete

```sh
cd linux
make deb        # genera dist/keyboard-cleaner_<versión>_all.deb
make install    # lo instala (pide contraseña)
```

## Línea de comandos

```sh
make install          # instala `keylock` en /usr/local/bin
keylock               # bloquea teclado + trackpad hasta Control + U
keylock -t 120        # se desbloquea solo a los 120 s
keylock -k            # solo teclado
keylock --allow-system-keys
keylock -d            # modo debug
```

## Estructura

| Ruta | Qué es |
| --- | --- |
| `Sources/KeylockCore` | `InputLocker`: event tap a nivel HID (compartido) |
| `Sources/keylock` | CLI original (ArgumentParser) |
| `Sources/KeyboardCleaner` | App de barra de menús (AppKit) |
| `scripts/bundle.sh` | Arma y firma el `.app` |
| `scripts/make-icon.swift` | Genera el ícono |

## Licencia

MIT. Código original © 2023 Faraz Vahedi; ver `LICENSE`.
