using System.Drawing.Imaging;
using Microsoft.Win32;
using static KeySpa.Native;

namespace KeySpa;

/// <summary>Opciones de la línea de comandos (las mismas que en Linux, más las de prueba).</summary>
internal sealed record Options(
    bool Hidden, bool LockKeyboard, bool LockAll, bool Quit,
    bool DemoWindow, bool DemoCurtain, bool DemoMenu, int? Seconds, string? ExportDir)
{
    public bool Demo => DemoWindow || DemoCurtain || DemoMenu;

    public static Options Parse(string[] args)
    {
        string? Value(string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
        int? secs = int.TryParse(Value("--segundos"), out var n) ? Math.Clamp(n, 1, InputBlocker.MaxSeconds) : null;
        var theme = Value("--tema");
        if (theme != null) Theme.Forced = theme;
        return new Options(
            args.Contains("--oculto"), args.Contains("--teclado"), args.Contains("--todo"), args.Contains("--salir"),
            args.Contains("--demo-ventana"), args.Contains("--demo-cortina"), args.Contains("--demo-menu"), secs, Value("--exportar-capturas"));
    }
}

/// <summary>
/// El corazón de la app: ícono en la bandeja, ventana, cortinas y bloqueo.
/// Todo corre en el hilo de la interfaz salvo los ganchos (ver InputBlocker).
/// </summary>
internal sealed class Controller : ApplicationContext
{
    public Settings Settings { get; } = Settings.Load();
    public Theme Theme { get; private set; }
    public bool TrayAvailable => tray != null;

    readonly SynchronizationContext ui;
    readonly bool demo;
    readonly NotifyIcon? tray;
    readonly System.Windows.Forms.Timer ticker = new() { Interval = 250 };
    readonly List<CurtainForm> curtains = new();
    MainForm? window;
    InputBlocker? blocker;
    bool locked;
    long deadline;
    IntPtr previousWindow;

    public Controller(Options o)
    {
        ui = SynchronizationContext.Current!;
        demo = o.Demo;
        Theme = Theme.For(Settings.Tema);
        ticker.Tick += (_, _) => Tick();
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        Autostart.Refresh();

        tray = new NotifyIcon
        {
            Icon = Draw.AppIconIco(SystemInformation.SmallIconSize),
            Text = "KeySpa",
            ContextMenuStrip = MenuRenderer.Create(Theme, MenuScale),
        };
        tray.ContextMenuStrip.Opening += (_, _) => FillTrayMenu();
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowWindow(); };
        FillTrayMenu();
        tray.Visible = true;

        if (o.DemoCurtain) Lock(o.LockAll, o.Seconds);
        else if (o.DemoMenu) ui.Post(_ => ShowDemoMenu(), null);
        else Handle(o);
    }

    static float MenuScale
    {
        get { using var g = Graphics.FromHwnd(IntPtr.Zero); return g.DpiX / 96f; }
    }

    /// <summary>Argumentos de este proceso o de uno nuevo (que se cierra y nos los pasa).</summary>
    public void Handle(Options o)
    {
        if (o.Quit) { ExitApp(); return; }
        if (o.LockKeyboard) Lock(false, o.Seconds);
        else if (o.LockAll) Lock(true, o.Seconds);
        else if (!o.Hidden || tray == null) ShowWindow();
    }

    // ---- ventana ------------------------------------------------------------

    public void ShowWindow()
    {
        if (locked) return;
        if (window == null || window.IsDisposed) window = new MainForm(this);
        window.Sync();
        window.Show();
        if (window.WindowState == FormWindowState.Minimized) window.WindowState = FormWindowState.Normal;
        window.Activate();
        SetForegroundWindow(window.Handle);
    }

    public void WindowHidden()
    {
        if (Settings.AvisoBandeja || tray == null) return;
        Settings.AvisoBandeja = true;
        Settings.Save();
        tray.ShowBalloonTip(4000, "KeySpa sigue aquí",
            "Lo encuentras junto al reloj (o en la flecha ^). Para cerrarlo: clic derecho → Salir.", ToolTipIcon.None);
    }

    // ---- ajustes ------------------------------------------------------------

    public void SetSeconds(int s) { Settings.Segundos = s; Settings.Save(); Refresh(); }
    public void SetMultimedia(bool on) { Settings.Multimedia = on; Settings.Save(); Refresh(); }
    public void SetSounds(bool on) { Settings.Sonidos = on; Settings.Save(); Refresh(); }
    public void SetAutostart(bool on) { Autostart.Enabled = on; Refresh(); }
    public void SetTheme(string t) { Settings.Tema = t; Settings.Save(); ApplyTheme(); Refresh(); }

    /// <summary>Aplica el tema al instante: ventana y menús (la cortina es siempre negra).</summary>
    void ApplyTheme()
    {
        var t = Theme.For(Settings.Tema);
        if (t == Theme) return;
        Theme = t;
        if (tray?.ContextMenuStrip is { } m)
        {
            m.Renderer = new MenuRenderer(Theme, MenuScale);
            m.Invalidate();
        }
        window?.Invalidate();
        Log.Write($"tema {(Theme.Dark ? "oscuro" : "claro")}");
    }

    void Refresh()
    {
        window?.Sync();
        if (tray != null) tray.Text = locked ? "KeySpa: bloqueado" : "KeySpa";
    }

    void OnPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.Color)) return;
        ApplyTheme();
    }

    void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        // Si Windows se bloquea (Windows + L no se puede frenar), KeySpa suelta
        // el teclado para que puedas escribir tu contraseña.
        if (e.Reason == SessionSwitchReason.SessionLock) Unlock("sesion");
    }

    // ---- menús --------------------------------------------------------------

    void FillTrayMenu()
    {
        if (tray?.ContextMenuStrip is not { } m) return;
        float s = MenuScale;
        foreach (ToolStripItem old in m.Items.Cast<ToolStripItem>().ToList()) old.Dispose();
        m.Items.Clear();
        if (locked)
        {
            m.Items.Add(MenuRenderer.Item("Desbloquear", s, (_, _) => Unlock("menu")));
            return;
        }
        m.Items.Add(MenuRenderer.Item("Limpiar teclado", s, (_, _) => Lock(false)));
        m.Items.Add(MenuRenderer.Item("Limpiar teclado y mouse", s, (_, _) => Lock(true)));
        m.Items.Add(new ToolStripSeparator());
        var timer = MenuRenderer.Item($"Desbloqueo automático: {Settings.Label(Settings.Segundos)}", s);
        foreach (var secs in Settings.Choices)
            timer.DropDownItems.Add(MenuRenderer.Item(Settings.Label(secs), s, (_, _) => SetSeconds(secs), "radio", secs == Settings.Segundos));
        MenuRenderer.Style((ToolStripDropDownMenu)timer.DropDown, Theme, s);
        m.Items.Add(timer);
        m.Items.Add(MenuRenderer.Item("Bloquear volumen, brillo y multimedia", s, (_, _) => SetMultimedia(!Settings.Multimedia), "check", Settings.Multimedia));
        m.Items.Add(MenuRenderer.Item("Sonidos", s, (_, _) => SetSounds(!Settings.Sonidos), "check", Settings.Sonidos));
        m.Items.Add(MenuRenderer.Item("Abrir al iniciar sesión", s, (_, _) => SetAutostart(!Autostart.Enabled), "check", Autostart.Enabled));
        var look = MenuRenderer.Item($"Apariencia: {Settings.ThemeName(Settings.Tema)}", s);
        foreach (var (key, text, _) in Settings.Themes)
            look.DropDownItems.Add(MenuRenderer.Item(text, s, (_, _) => SetTheme(key), "radio", key == Settings.Tema));
        MenuRenderer.Style((ToolStripDropDownMenu)look.DropDown, Theme, s);
        m.Items.Add(look);
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(MenuRenderer.Item("Abrir ventana", s, (_, _) => ShowWindow()));
        m.Items.Add(MenuRenderer.Item("Salir", s, (_, _) => ExitApp()));
    }

    /// <summary>Abre el menú de la bandeja (y el submenú del temporizador) para sacar capturas.</summary>
    void ShowDemoMenu()
    {
        if (tray?.ContextMenuStrip is not { } m) return;
        FillTrayMenu();
        var wa = Screen.PrimaryScreen!.WorkingArea;
        m.Show(new Point(wa.Left + wa.Width / 3, wa.Top + wa.Height / 4));
        if (m.Items.OfType<ToolStripMenuItem>().FirstOrDefault(i => i.HasDropDownItems) is { } timer)
        {
            timer.Select();
            timer.ShowDropDown();
        }
    }

    public ContextMenuStrip BuildTimerMenu()
    {
        float s = window?.DeviceDpi / 96f ?? MenuScale;
        var m = MenuRenderer.Create(Theme, s);
        foreach (var secs in Settings.Choices)
            m.Items.Add(MenuRenderer.Item(Settings.Label(secs).ToUpperInvariant(), s, (_, _) => SetSeconds(secs), "radio", secs == Settings.Segundos));
        m.Closed += (_, _) => ui.Post(_ => m.Dispose(), null);
        return m;
    }

    // ---- bloqueo ------------------------------------------------------------

    public void Lock(bool pointer, int? seconds = null)
    {
        if (locked) return;
        int secs = Math.Clamp(seconds ?? Settings.Segundos, 1, InputBlocker.MaxSeconds);
        window?.Hide();
        previousWindow = GetForegroundWindow();

        if (!demo)
        {
            var b = new InputBlocker(pointer, Settings.Multimedia, ui, Unlock);
            var error = b.Start(secs);
            if (error != null)
            {
                Log.Error("error al bloquear: " + error);
                MessageBox.Show(error, "KeySpa: no se pudo bloquear el teclado", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            blocker = b;
            Program.CurrentBlocker = b;
        }

        locked = true;
        deadline = Environment.TickCount64 + secs * 1000L;
        foreach (var screen in Screen.AllScreens)
        {
            var c = new CurtainForm(screen, pointer, screen.Primary, SecondsLeft, () => Unlock("boton"), demo);
            curtains.Add(c);
            c.Show();
        }
        ticker.Start();
        if (Settings.Sonidos) Sounds.Locked();
        Log.Write($"bloqueado {(pointer ? "todo" : "teclado")} {secs}");
        Refresh();
    }

    int SecondsLeft() => (int)Math.Max(0, Math.Ceiling((deadline - Environment.TickCount64) / 1000.0));

    void Tick()
    {
        if (!locked) return;
        if (Environment.TickCount64 >= deadline) { Unlock("temporizador"); return; }
        foreach (var c in curtains) c.Tick();
    }

    public void Unlock(string reason)
    {
        if (!locked) return;
        locked = false;
        ticker.Stop();
        blocker?.Stop();
        blocker = null;
        Program.CurrentBlocker = null;
        foreach (var c in curtains) c.CloseForGood();
        curtains.Clear();
        if (Settings.Sonidos) Sounds.Unlocked();
        Log.Write($"desbloqueado {reason}");
        // Devolver el foco a la ventana que estabas usando antes de limpiar.
        if (previousWindow != IntPtr.Zero && IsWindow(previousWindow)) SetForegroundWindow(previousWindow);
        previousWindow = IntPtr.Zero;
        Refresh();
    }

    public void ExitApp()
    {
        Unlock("salir");
        SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        window?.Dispose();
        Log.Write("salir");
        ExitThread();
    }

    // ---- capturas (para la documentación y la integración continua) ----------

    public static void ExportScreenshots(string dir)
    {
        Directory.CreateDirectory(dir);
        File.WriteAllLines(Path.Combine(dir, "fuentes.txt"), Fonts.Report);
        foreach (var (name, theme) in new[] { ("windows-ventana", Theme.Light), ("windows-ventana-oscuro", Theme.DarkTheme) })
        {
            var st = new Settings { Tema = theme.Dark ? "oscuro" : "claro" };
            float h;
            using (var probe = new Bitmap(1, 1))
            using (var pg = Graphics.FromImage(probe))
                h = KeySpa.MainForm.Render(pg, false, 1, theme, st, false, true, null, null, null, new());
            using var bmp = new Bitmap((int)KeySpa.MainForm.LogicalWidth, (int)Math.Ceiling(h), PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                KeySpa.MainForm.Render(g, true, 1, theme, st, false, true, null, null, null, new());
            bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
        }
        foreach (var (name, pointer) in new[] { ("windows-cortina", false), ("windows-cortina-mouse", true) })
        {
            using var bmp = new Bitmap(1920, 1080, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                CurtainForm.Render(g, bmp.Size, 1, pointer, "1:58", false, out _, out _);
            bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
        }
    }
}
