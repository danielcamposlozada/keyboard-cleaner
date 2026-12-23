using System.IO.Pipes;
using System.Text;

namespace KeySpa;

/// <summary>
/// KeySpa para Windows: bloquea el teclado (y si quieres el mouse o touchpad)
/// para limpiarlo sin escribir nada por accidente. Mismo comportamiento y
/// diseño que la versión de Linux. Basado en keylock (MIT) de kfv.
/// </summary>
internal static class Program
{
    /// <summary>El bloqueo activo, para soltarlo pase lo que pase (incluso si la app se cae).</summary>
    public static volatile InputBlocker? CurrentBlocker;

    static string PipeName => $"KeySpa-{Environment.UserName}-{System.Diagnostics.Process.GetCurrentProcess().SessionId}";

    [STAThread]
    static int Main(string[] args)
    {
        // Pase lo que pase, si algo falla se suelta el teclado primero.
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Crash(e.ExceptionObject as Exception);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => ReleaseInput();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Crash(e.Exception);

        var o = Options.Parse(args);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Fonts.Load();

        if (o.ExportDir != null)
        {
            Controller.ExportScreenshots(o.ExportDir);
            return 0;
        }

        // Una sola instancia (los modos de demostración no la necesitan).
        Mutex? mutex = null;
        if (!o.Demo)
        {
            mutex = new Mutex(true, @"Local\KeySpa-una-instancia", out bool first);
            if (!first)
            {
                SendToRunning(args);
                return 0;
            }
            if (o.Quit) return 0;     // no había nada que cerrar
        }

        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        var app = new Controller(o);
        if (!o.Demo) Listen(app);
        Application.Run(app);
        ReleaseInput();
        GC.KeepAlive(mutex);
        return 0;
    }

    static void ReleaseInput()
    {
        try { CurrentBlocker?.Release("salida"); } catch { }
    }

    static void Crash(Exception? e)
    {
        ReleaseInput();
        Log.Error("error inesperado: " + e);
    }

    // ---- otra instancia nos pasa sus argumentos por una tubería con nombre ----

    static void SendToRunning(string[] args)
    {
        try
        {
            // Deja que la instancia abierta traiga su ventana al frente.
            Native.AllowSetForegroundWindow(-1);
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(3000);
            var data = Encoding.UTF8.GetBytes(string.Join("\n", args) + "\n\0");
            client.Write(data, 0, data.Length);
            client.Flush();
        }
        catch (Exception e) { Log.Error("no se pudo hablar con KeySpa abierto: " + e.Message); }
    }

    static void Listen(Controller app)
    {
        var ui = SynchronizationContext.Current!;
        var t = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1);
                    server.WaitForConnection();
                    using var reader = new StreamReader(server, Encoding.UTF8);
                    var text = reader.ReadToEnd().TrimEnd('\0', '\n');
                    var args = text.Length == 0 ? Array.Empty<string>() : text.Split('\n').Where(a => a != "\0").ToArray();
                    ui.Post(_ => app.Handle(Options.Parse(args)), null);
                }
                catch (Exception e)
                {
                    Log.Error("tubería: " + e.Message);
                    Thread.Sleep(500);
                }
            }
        }) { IsBackground = true, Name = "KeySpa instancia" };
        t.Start();
    }
}
