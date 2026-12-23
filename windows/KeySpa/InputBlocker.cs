using System.Diagnostics;
using static KeySpa.Native;

namespace KeySpa;

/// <summary>
/// Bloquea el teclado (y si se pide el mouse) con ganchos de bajo nivel
/// WH_KEYBOARD_LL / WH_MOUSE_LL. Funciona como usuario normal, sin admin.
///
/// Reglas de seguridad:
///  * Los ganchos viven en un hilo propio con su bucle de mensajes, así nada de
///    lo que haga la ventana (dibujar, un diálogo, un cuelgue) los retrasa.
///    Windows quita en silencio un gancho que tarda más de ~300 ms.
///  * Las funciones de gancho nunca bloquean: solo leen la tecla, comparan y
///    devuelven. Para avisar a la interfaz usan Post (un mensaje en cola).
///  * Tres redes para que el temporizador SIEMPRE desbloquee: el propio gancho
///    deja pasar todo al llegar la hora, un temporizador del sistema quita los
///    ganchos aunque la ventana esté colgada, y el tope duro es de 10 minutos.
///  * Al salir (o si la app se cae) se quitan los ganchos; y si el proceso
///    muere, Windows los quita solo.
///  * Ctrl + Alt + Supr y Windows + L no se pueden bloquear: Windows los
///    atiende antes que cualquier programa.
/// </summary>
internal sealed class InputBlocker : IDisposable
{
    public const int MaxSeconds = 600;

    // Teclas de volumen, multimedia y navegador: se dejan pasar si el usuario
    // apaga «Bloquear volumen, brillo y multimedia».
    static readonly bool[] MediaKeys = BuildMediaKeys();

    readonly bool pointer;
    readonly bool blockMedia;
    readonly SynchronizationContext ui;
    readonly Action<string> onUnlock;

    // Se guardan en campos para que el recolector de basura no los libere.
    readonly LowLevelProc keyboardProc;
    readonly LowLevelProc mouseProc;

    Thread? thread;
    uint threadId;
    IntPtr keyboardHook, mouseHook;
    System.Threading.Timer? watchdog;
    long deadline;              // Environment.TickCount64 en ms
    volatile bool active;
    int signaled;               // 1 cuando ya se pidió desbloquear
    bool ctrlDown;
    readonly bool[] downBeforeLock = new bool[256];

    public InputBlocker(bool pointer, bool blockMedia, SynchronizationContext ui, Action<string> onUnlock)
    {
        this.pointer = pointer;
        this.blockMedia = blockMedia;
        this.ui = ui;
        this.onUnlock = onUnlock;
        keyboardProc = KeyboardHook;
        mouseProc = MouseHook;
    }

    public bool IsActive => active;

    /// <summary>Instala los ganchos. Devuelve un mensaje de error o null.</summary>
    public string? Start(int seconds)
    {
        seconds = Math.Clamp(seconds, 1, MaxSeconds);
        // Teclas que ya estaban apretadas (p. ej. el Enter que abrió el bloqueo):
        // su «soltar» se deja pasar para que Windows no las crea trabadas.
        for (int vk = 1; vk < 256; vk++)
            downBeforeLock[vk] = (GetAsyncKeyState(vk) & 0x8000) != 0;
        ctrlDown = downBeforeLock[0x11] || downBeforeLock[0xA2] || downBeforeLock[0xA3];
        deadline = Environment.TickCount64 + seconds * 1000L;

        string? error = null;
        using var ready = new ManualResetEventSlim(false);
        thread = new Thread(() => Run(ready, e => error = e)) { IsBackground = true, Name = "KeySpa hooks" };
        thread.Start();
        if (!ready.Wait(5000)) error ??= "Los ganchos de teclado no respondieron.";
        if (error != null) { Stop(); return error; }

        // Red de seguridad independiente de la ventana.
        watchdog = new System.Threading.Timer(_ => Release("temporizador"), null, seconds * 1000 + 250, Timeout.Infinite);
        return null;
    }

    void Run(ManualResetEventSlim ready, Action<string> fail)
    {
        threadId = GetCurrentThreadId();
        PeekMessageW(out _, IntPtr.Zero, WM_USER, WM_USER, PM_NOREMOVE);   // crea la cola de mensajes
        var module = GetModuleHandleW(null);
        keyboardHook = SetWindowsHookExW(WH_KEYBOARD_LL, keyboardProc, module, 0);
        if (keyboardHook == IntPtr.Zero)
        {
            fail($"No se pudo instalar el bloqueo de teclado (error {System.Runtime.InteropServices.Marshal.GetLastWin32Error()}).");
            ready.Set();
            return;
        }
        if (pointer)
        {
            mouseHook = SetWindowsHookExW(WH_MOUSE_LL, mouseProc, module, 0);
            if (mouseHook == IntPtr.Zero)
            {
                UnhookWindowsHookEx(keyboardHook);
                keyboardHook = IntPtr.Zero;
                fail($"No se pudo instalar el bloqueo de mouse (error {System.Runtime.InteropServices.Marshal.GetLastWin32Error()}).");
                ready.Set();
                return;
            }
        }
        active = true;
        ready.Set();
        try
        {
            while (GetMessageW(out var msg, IntPtr.Zero, 0, 0) > 0) { /* los ganchos se atienden aquí */ }
        }
        finally
        {
            active = false;
            Unhook();
        }
    }

    void Unhook()
    {
        if (keyboardHook != IntPtr.Zero) { UnhookWindowsHookEx(keyboardHook); keyboardHook = IntPtr.Zero; }
        if (mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
    }

    /// <summary>
    /// Suelta el teclado ya mismo, desde cualquier hilo y sin esperar a nadie:
    /// apaga el filtro, cierra el hilo de los ganchos y avisa a la interfaz.
    /// </summary>
    public void Release(string reason)
    {
        active = false;
        if (threadId != 0) PostThreadMessageW(threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        if (Interlocked.Exchange(ref signaled, 1) == 0)
            ui.Post(_ => onUnlock(reason), null);
    }

    /// <summary>Quita los ganchos y espera (poco) a que el hilo termine. Sin avisar a la interfaz.</summary>
    public void Stop()
    {
        Interlocked.Exchange(ref signaled, 1);
        active = false;
        watchdog?.Dispose();
        watchdog = null;
        if (threadId != 0) PostThreadMessageW(threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        if (thread != null && thread != Thread.CurrentThread) thread.Join(1500);
    }

    public void Dispose() => Stop();

    // ---- funciones de gancho: rápidas, sin bloquear nunca ----------------

    unsafe IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0 || !active) return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        if (Environment.TickCount64 >= deadline)
        {
            Release("temporizador");                // llegó la hora: todo pasa
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }
        var k = (KBDLLHOOKSTRUCT*)lParam;
        int vk = (int)(k->vkCode & 0xFF);
        int msg = (int)wParam;
        bool down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
        bool up = msg == WM_KEYUP || msg == WM_SYSKEYUP;

        if (vk is 0x11 or 0xA2 or 0xA3)             // Ctrl (izquierdo o derecho)
        {
            if (down) ctrlDown = true;
            else if (up) ctrlDown = false;
        }
        if (down && vk == 0x55 && ctrlDown)          // Ctrl + U
        {
            Release("ctrl-u");
            return (IntPtr)1;
        }
        if (up && downBeforeLock[vk])                // soltar una tecla que ya estaba apretada
        {
            downBeforeLock[vk] = false;
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }
        if (!blockMedia && MediaKeys[vk]) return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        return (IntPtr)1;                             // tecla descartada
    }

    IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0 || !active) return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        if (Environment.TickCount64 >= deadline)
        {
            Release("temporizador");
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }
        int msg = (int)wParam;
        int vk = msg switch { WM_LBUTTONUP => 0x01, WM_RBUTTONUP => 0x02, WM_MBUTTONUP => 0x04, WM_XBUTTONUP => 0x05, _ => 0 };
        if (vk != 0 && downBeforeLock[vk])
        {
            downBeforeLock[vk] = false;
            if (vk == 0x05) downBeforeLock[0x06] = false;
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }
        return (IntPtr)1;                             // clic, movimiento o rueda descartados
    }

    static bool[] BuildMediaKeys()
    {
        var m = new bool[256];
        for (int vk = 0xA6; vk <= 0xB7; vk++) m[vk] = true;  // navegador, volumen, multimedia, lanzadores
        m[0x5F] = true;                                       // VK_SLEEP
        return m;
    }
}
