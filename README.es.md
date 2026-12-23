<div align="center">
  <img src="docs/icon.png" width="128" alt="Ícono de KeySpa: un teclado con burbujas">
  <h1>KeySpa</h1>
  <p><b>Bloquea el teclado (y el mouse o trackpad) mientras lo limpias. Gratis y de código abierto, para Windows, Linux y macOS.</b></p>
  <p><a href="https://github.com/danielcamposlozada/keyspa/releases/latest">Descargar</a> · <a href="https://noamdan.com/keyspa">Página web</a> · <a href="README.md">English</a></p>
  <img src="docs/screenshots/cortina.png" width="900" alt="Pantalla negra de KeySpa: teclado bloqueado, atajo Control + U y cuenta regresiva">
</div>

**KeySpa** (antes *Keyboard Cleaner*) desactiva el teclado, y si quieres el mouse o trackpad, para que puedas limpiarlo sin escribir, hacer clic ni borrar nada por accidente. Vive en la bandeja (Windows y Linux) o en la barra de menús (macOS), tapa todas las pantallas con una cortina negra y se desbloquea con **Control + U** o solo, como máximo a los 10 minutos. Tiene modo claro, oscuro o automático (como el sistema).

**Descargas:** [instalador para Windows](https://github.com/danielcamposlozada/keyspa/releases/latest) (`KeySpa-X.Y.Z-setup.exe`) · [Linux .deb](https://github.com/danielcamposlozada/keyspa/releases/latest) (`keyspa_X.Y.Z_all.deb`) · [macOS zip](https://github.com/danielcamposlozada/keyspa/releases/latest) (`KeySpa-X.Y.Z.zip`)

## ¿Cómo bloquear el teclado para limpiarlo en Windows?

1. Baja `KeySpa-X.Y.Z-setup.exe` de la [última versión](https://github.com/danielcamposlozada/keyspa/releases/latest) y ábrelo.
2. La app no está firmada, así que **SmartScreen** puede decir «Windows protegió tu PC». Pulsa **Más información → Ejecutar de todas formas**.
3. El instalador es solo para tu usuario: no pide contraseña de administrador. Marca «Abrir KeySpa al iniciar sesión» si la quieres siempre a mano.
4. Abre **KeySpa** desde el menú Inicio y elige **Limpiar teclado** o **Limpiar teclado y mouse**.
5. Limpia. Pulsa **Control + U** al terminar, o espera al temporizador.

Funciona en Windows 10 y 11 de 64 bits, sin instalar nada más (.NET va dentro del `.exe`). ¿Sin instalador? Baja `KeySpa-X.Y.Z-windows-x64.zip` (o `-arm64.zip` para Windows en ARM), descomprímelo y abre `KeySpa.exe`. KeySpa queda en la bandeja, junto al reloj; si no lo ves, abre la flecha **^** de la barra de tareas.

<img src="docs/screenshots/windows-cortina.png" width="820" alt="Cortina de KeySpa en Windows: teclado bloqueado, Control + U y cuenta regresiva">

## ¿Cómo bloquear el teclado para limpiarlo en Linux?

1. Baja `keyspa_X.Y.Z_all.deb` de la [última versión](https://github.com/danielcamposlozada/keyspa/releases/latest).
2. Ábrelo con doble clic (o `sudo apt install ./keyspa_*.deb`).
3. Abre **KeySpa** y elige **Limpiar teclado** o **Limpiar teclado y mouse**.
4. Limpia. Pulsa **Control + U** al terminar.

Probado en Linux Mint 22 (Cinnamon); el paquete es para distribuciones basadas en Debian.

## ¿Cómo bloquear el teclado para limpiarlo en Mac?

1. Baja `KeySpa-X.Y.Z.zip` de la [última versión](https://github.com/danielcamposlozada/keyspa/releases/latest), descomprímelo y mueve **KeySpa** a **Aplicaciones**.
2. La app no está notarizada: intenta abrirla, ve a **Ajustes del Sistema → Privacidad y seguridad** y pulsa **Abrir igualmente**.
3. Da el permiso de **Accesibilidad**.
4. Elige qué bloquear desde el ícono de la barra de menús. **Control + U** desbloquea.

Funciona en macOS 14 o superior, Apple Silicon e Intel.

## Preguntas frecuentes

**¿Tiene modo oscuro?** Sí. En **Apariencia** eliges **Automático (como el sistema)**, **Claro** u **Oscuro**. Está en los ajustes de la ventana (Windows y Linux) y en el menú de la bandeja o de la barra de menús (en los tres sistemas), y se aplica al instante, sin reiniciar. La cortina negra de limpieza es igual en todos los modos.

**¿Me puedo quedar bloqueado?** No. Control + U desbloquea siempre y el temporizador lo hace solo a los 10 minutos como máximo.

**¿Bloquea el botón de encendido?** En Linux sí, con la opción de multimedia activada. En Windows y Mac el botón de encendido no se puede bloquear por software. En la mayoría de las laptops con Windows el brillo lo maneja el propio equipo, así que esas teclas pueden seguir funcionando; el volumen y la multimedia sí se bloquean.

**¿Bloquea Control + Alt + Supr o Windows + L?** No: Windows los atiende antes que cualquier app, a propósito. Si pulsas Windows + L mientras limpias, Windows se bloquea y KeySpa se desbloquea para que puedas escribir tu contraseña. Los gestos de varios dedos del touchpad y las pantallas táctiles también pueden seguir funcionando.

**Windows dice «Windows protegió tu PC». ¿Es seguro?** Es el aviso de SmartScreen para apps sin firma de desarrolladores pequeños, no un virus. KeySpa es de código abierto y se compila en GitHub Actions desde este repositorio; el SHA-256 de cada descarga está en las notas de la versión. Pulsa **Más información → Ejecutar de todas formas**.

**¿Necesita permisos de administrador?** En Windows no (se instala para tu usuario). En Mac solo el permiso de Accesibilidad. En Linux el ayudante usa `pkexec`, sin contraseña para el usuario frente a la máquina.

**¿Cómo lo desinstalo en Windows?** **Configuración → Aplicaciones → Aplicaciones instaladas → KeySpa → Desinstalar**. La versión portátil es solo `KeySpa.exe`: ciérrala desde la bandeja y bórrala.

**¿Guarda lo que escribo?** No. Las teclas se descartan; solo se busca Control + U. La app no usa la red.

**¿Es gratis?** Sí, con licencia MIT.

El detalle técnico y cómo compilar están en el [README en inglés](README.md). KeySpa se basa en [kfv/keylock](https://github.com/kfv/keylock) (MIT) de Faraz Vahedi.
