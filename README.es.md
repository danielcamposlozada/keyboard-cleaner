<div align="center">
  <img src="docs/icon.png" width="128" alt="Ícono de KeySpa: un teclado con burbujas">
  <h1>KeySpa</h1>
  <p><b>Bloquea el teclado (y el mouse o trackpad) mientras lo limpias. Gratis y de código abierto, para Linux y macOS.</b></p>
  <p><a href="https://github.com/danielcamposlozada/keyspa/releases/latest">Descargar</a> · <a href="https://noamdan.com/keyspa">Página web</a> · <a href="README.md">English</a></p>
  <img src="docs/screenshots/cortina.png" width="900" alt="Pantalla negra de KeySpa: teclado bloqueado, atajo Control + U y cuenta regresiva">
</div>

**KeySpa** (antes *Keyboard Cleaner*) desactiva el teclado, y si quieres el mouse o trackpad, para que puedas limpiarlo sin escribir, hacer clic ni borrar nada por accidente. Vive en la bandeja (Linux) o en la barra de menús (macOS), tapa todas las pantallas con una cortina negra y se desbloquea con **Control + U** o solo, como máximo a los 10 minutos.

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

**¿Me puedo quedar bloqueado?** No. Control + U desbloquea siempre y el temporizador lo hace solo a los 10 minutos como máximo.

**¿Bloquea el botón de encendido?** En Linux sí, con la opción de multimedia activada. En Mac, el botón de encendido / Touch ID no se puede bloquear por software.

**¿Guarda lo que escribo?** No. Las teclas se descartan; solo se busca Control + U. La app no usa la red.

**¿Es gratis?** Sí, con licencia MIT.

El detalle técnico y cómo compilar están en el [README en inglés](README.md). KeySpa se basa en [kfv/keylock](https://github.com/kfv/keylock) (MIT) de Faraz Vahedi.
