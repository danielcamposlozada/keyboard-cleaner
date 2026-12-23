using static KeySpa.Native;

namespace KeySpa;

/// <summary>
/// Ventana pequeña, dibujada a mano con el sistema de diseño: encabezado con
/// la marca, dos «monolitos» negros (Limpiar teclado / teclado y mouse), el
/// atajo CTRL + U y el panel de ajustes. Se puede usar con teclado: Tab,
/// Mayús + Tab, Enter / Espacio y Esc.
/// </summary>
internal sealed class MainForm : Form
{
    public const float LogicalWidth = 488;

    readonly Controller app;
    readonly List<(string Id, RectangleF Rect)> hits = new();
    static readonly string[] FocusOrder = { "slabA", "slabB", "timer", "multimedia", "sonidos", "autostart", "tema-auto", "tema-claro", "tema-oscuro", "close" };
    string? hover, pressed;
    int focus = -1;
    bool showFocus;
    float logicalHeight = 860;

    public MainForm(Controller app)
    {
        this.app = app;
        Text = "KeySpa";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;
        Icon = Draw.AppIconIco(new Size(32, 32));
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        DoubleBuffered = true;
        ResizeToContent();
    }

    float S => DeviceDpi / 96f;
    Theme T => app.Theme;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.Style |= WS_MINIMIZEBOX | WS_SYSMENU;     // minimizar desde la barra de tareas
            cp.ClassStyle |= CS_DROPSHADOW;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SquareCorners(Handle);
        ResizeToContent();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ResizeToContent();
        Invalidate();
    }

    void ResizeToContent()
    {
        using var g = CreateGraphics();
        logicalHeight = Measure(g, null);
        ClientSize = new Size((int)Math.Ceiling(LogicalWidth * S), (int)Math.Ceiling(logicalHeight * S));
    }

    public void Sync() => Invalidate();

    // ---- dibujo ----------------------------------------------------------

    protected override void OnPaint(PaintEventArgs e) => Measure(e.Graphics, e);

    /// <summary>Calcula (y si hay PaintEventArgs, dibuja) la ventana. Devuelve la altura lógica.</summary>
    float Measure(Graphics g, PaintEventArgs? paint)
        => Render(g, paint != null, S, T, app.Settings, Autostart.Enabled, app.TrayAvailable, hover, pressed,
                  showFocus && focus >= 0 ? FocusOrder[focus] : null, hits);

    public static float Render(Graphics g, bool paint, float s, Theme t, Settings st, bool autostart, bool tray,
                               string? hover, string? pressed, string? focused, List<(string, RectangleF)> hits)
    {
        hits.Clear();
        Draw.Setup(g);
        RectangleF R(float x, float y, float w, float h) => new(x * s, y * s, w * s, h * s);
        float W = LogicalWidth;
        float H = 0;

        void Ring(string id, RectangleF r)
        {
            if (paint && focused == id)
                Draw.Border(g, t.Cobalt, RectangleF.Inflate(r, 6 * s, 6 * s), 3 * s);
        }

        // Al final se conoce la altura: el fondo se pinta primero con una altura generosa.
        if (paint) g.Clear(t.Bg);

        // encabezado
        float mid = 26;
        float markW = 0;
        if (paint)
        {
            markW = Draw.TextMid(g, "KeySpa", Fonts.Display(26 * s), t.Ink, 24 * s, mid * s, -1 * s);
            Draw.TextMid(g, "LIMPIEZA DE TECLADO", Fonts.Mono(11 * s), t.Mute, 24 * s + markW + 16 * s, (mid + 1) * s, 0.4f * s);
            Draw.Fill(g, t.Ink, R(0, 52, W, 3));
        }
        var close = R(W - 48, 10, 32, 32);
        hits.Add(("close", close));
        if (paint)
        {
            bool hc = hover == "close";
            if (hc) Draw.Fill(g, pressed == "close" ? t.Cobalt : t.Ink, close);
            using var pen = new Pen(hc ? (pressed == "close" ? t.OnCobalt : t.Bg) : t.Ink, 2 * s);
            float cx = close.X + close.Width / 2, cy = close.Y + close.Height / 2, d = 5.5f * s;
            g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d);
            g.DrawLine(pen, cx - d, cy + d, cx + d, cy - d);
            Ring("close", close);
        }

        // 01 — elige qué bloquear
        if (paint) Draw.TextMid(g, "01 — ELIGE QUÉ BLOQUEAR", Fonts.Mono(11 * s), t.Mute, 24 * s, 87 * s, 0.4f * s);
        float y = 103;
        var slabs = new[]
        {
            ("slabA", "A / SOLO TECLADO", "Limpiar teclado", new[] { "El mouse sigue funcionando y aparece un botón", "«Desbloquear» en pantalla." }),
            ("slabB", "B / TECLADO + MOUSE", "Limpiar teclado y mouse", new[] { "Bloquea todo: teclas, clics, movimiento y rueda." }),
        };
        foreach (var (id, kicker, title, desc) in slabs)
        {
            float h = 114 + 21 * (desc.Length - 1) + 31;
            var r = R(24, y, W - 48, h);
            hits.Add((id, r));
            if (paint)
            {
                bool hv = hover == id && pressed != id;
                Color bg = hv ? t.Cobalt : t.Ink;
                Color fg = hv ? t.OnCobalt : t.Bg;
                Draw.Fill(g, bg, r);
                if (pressed == id) Draw.Border(g, t.Cobalt, r, 3 * s);
                Draw.TextMid(g, kicker, Fonts.Mono(11 * s), Theme.Alpha(fg, 0.75), r.X + 19 * s, (y + 32) * s, 0.4f * s);
                var arrow = Fonts.MonoBold(20 * s);
                Draw.TextMid(g, "→", arrow, fg, r.Right - 19 * s - Draw.Width(g, "→", arrow), (y + 31) * s);
                Draw.TextMid(g, title, Fonts.Display(26 * s), fg, r.X + 19 * s, (y + 81) * s, -0.8f * s);
                for (int i = 0; i < desc.Length; i++)
                    Draw.TextMid(g, desc[i], Fonts.Body(13.5f * s), Theme.Alpha(fg, 0.82), r.X + 19 * s, (y + 114 + 21 * i) * s);
                Ring(id, r);
            }
            y += h + 9;
        }

        // atajo
        float hy = y + 21;
        if (paint)
        {
            var hint = Fonts.Mono(12 * s);
            float x = 24 * s + Draw.TextMid(g, "Para desbloquear", hint, t.Mute, 24 * s, hy * s) + 8 * s;
            var cf = Fonts.MonoBold(12 * s);
            float cw = Draw.Width(g, "CTRL + U", cf, 0.4f * s) + 16 * s;
            Draw.Fill(g, t.Cobalt, new RectangleF(x, (hy - 13) * s, cw, 26 * s));
            Draw.TextMid(g, "CTRL + U", cf, t.OnCobalt, x + 8 * s, hy * s, 0.4f * s);
            Draw.TextMid(g, "o espera al temporizador.", hint, t.Mute, x + cw + 8 * s, hy * s);
        }

        // 02 — ajustes
        float sy = hy + 52;
        if (paint) Draw.TextMid(g, "02 — AJUSTES", Fonts.Mono(11 * s), t.Mute, 24 * s, sy * s, 0.4f * s);
        float py = sy + 16;
        const float rowH = 58;
        var rows = new (string Id, string Label)[]
        {
            ("timer", "Desbloqueo automático"),
            ("multimedia", "Bloquear volumen, brillo y multimedia"),
            ("sonidos", "Sonidos"),
            ("autostart", "Abrir al iniciar sesión"),
            ("tema", "Apariencia"),
        };
        var panel = R(24, py, W - 48, 6 + rowH * rows.Length);
        if (paint)
        {
            Draw.Fill(g, t.Panel, panel);
            Draw.Border(g, t.Ink, panel, 3 * s);
        }
        for (int i = 0; i < rows.Length; i++)
        {
            float ry = py + 3 + rowH * i;
            float rmid = ry + rowH / 2;
            if (paint)
            {
                if (i > 0) Draw.Fill(g, t.Hair, R(27, ry, W - 54, 1));
                Draw.TextMid(g, rows[i].Label, Fonts.Body(15 * s), t.Ink, 43 * s, rmid * s);
            }
            string id = rows[i].Id;
            if (id == "timer")
            {
                var label = Settings.Label(st.Segundos).ToUpperInvariant();
                var f = Fonts.MonoBold(12 * s);
                float tw = Math.Max(Draw.Width(g, label, f, 0.4f * s) / s, 70);
                var r = R(W - 44 - (tw + 56), rmid - 18.5f, tw + 56, 37);
                hits.Add((id, r));
                if (paint)
                {
                    bool hv = hover == id;
                    Draw.Fill(g, hv ? t.Cobalt : t.Bg, r);
                    Draw.Border(g, hv ? t.Cobalt : t.Ink, r, 3 * s);
                    Color fg = hv ? t.OnCobalt : t.Ink;
                    Draw.TextMid(g, label, f, fg, r.X + 17 * s, rmid * s, 0.4f * s);
                    using var b = new SolidBrush(fg);
                    float ax = r.Right - 24 * s, ay = rmid * s;
                    g.FillPolygon(b, new[] { new PointF(ax - 6 * s, ay - 3.5f * s), new PointF(ax + 6 * s, ay - 3.5f * s), new PointF(ax, ay + 3.5f * s) });
                    Ring(id, r);
                }
            }
            else if (id == "tema")
            {
                // Tres botones cuadrados pegados (AUTO / CLARO / OSCURO); el elegido en cobalto.
                var f = Fonts.MonoBold(12 * s);
                const float bw = 3;
                var widths = Settings.Themes.Select(th => Draw.Width(g, th.Short, f, 0.4f * s) / s + 22).ToArray();
                float x = W - 44 - (widths.Sum() + bw * (widths.Length + 1));
                for (int k = 0; k < widths.Length; k++)
                {
                    var (key, _, shortText) = Settings.Themes[k];
                    string hid = "tema-" + key;
                    var r = R(x, rmid - 18.5f, widths[k] + 2 * bw, 37);
                    hits.Add((hid, r));
                    if (paint)
                    {
                        bool sel = st.Tema == key;
                        bool hv = hover == hid && !sel;
                        var inner = R(x + bw, rmid - 18.5f + bw, widths[k], 37 - 2 * bw);
                        Draw.Fill(g, sel ? t.Cobalt : hv ? t.Ink : t.Bg, inner);
                        Draw.Border(g, t.Ink, r, 3 * s);
                        Color fg = sel ? t.OnCobalt : hv ? t.Bg : t.Ink;
                        Draw.TextMid(g, shortText, f, fg, (x + bw + 11) * s, rmid * s, 0.4f * s);
                        Ring(hid, r);
                    }
                    x += widths[k] + bw;
                }
            }
            else
            {
                bool on = id switch { "multimedia" => st.Multimedia, "sonidos" => st.Sonidos, _ => autostart };
                var r = R(W - 44 - 50, rmid - 13, 50, 26);
                hits.Add((id, RectangleF.Inflate(r, 6 * s, 10 * s)));
                if (paint)
                {
                    bool hv = hover == id;
                    Draw.Fill(g, on ? t.Cobalt : t.Bg, r);
                    Draw.Border(g, t.Ink, r, 3 * s);
                    var knob = on ? R(W - 44 - 25, rmid - 10, 22, 20) : R(W - 44 - 47, rmid - 10, 22, 20);
                    Draw.Fill(g, hv && !on ? t.Cobalt : t.Ink, knob);
                    Ring(id, r);
                }
            }
        }

        // nota al pie
        float ny = py + 6 + rowH * rows.Length + 26;
        var lines = new List<string>();
        if (tray)
        {
            lines.Add("Al cerrar esta ventana KeySpa queda en la bandeja,");
            lines.Add("junto al reloj (o en la flecha ^ de la barra de tareas).");
        }
        lines.Add("Basado en keylock (MIT) de kfv.");
        if (paint)
            for (int i = 0; i < lines.Count; i++)
                Draw.TextMid(g, lines[i], Fonts.Mono(11 * s), t.Mute, 24 * s, (ny + 15.5f * i) * s);
        H = ny + 15.5f * (lines.Count - 1) + 28;

        // marco de 3 px (la ventana no tiene bordes de Windows)
        if (paint) Draw.Border(g, t.Ink, new RectangleF(0, 0, (float)Math.Ceiling(W * s), (float)Math.Ceiling(H * s)), Math.Max(1, MathF.Round(1 * s)));
        return H;
    }

    // ---- interacción -----------------------------------------------------

    string? HitTest(Point p)
    {
        foreach (var (id, r) in hits) if (r.Contains(p)) return id;
        return null;
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WM_NCHITTEST && (int)m.Result == HTCLIENT)
        {
            // Arrastrar la ventana desde el encabezado.
            var p = PointToClient(new Point((short)(m.LParam.ToInt64() & 0xFFFF), (short)((m.LParam.ToInt64() >> 16) & 0xFFFF)));
            if (p.Y < 52 * S && HitTest(p) == null) m.Result = HTCAPTION;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var h = HitTest(e.Location);
        if (h != hover)
        {
            hover = h;
            Cursor = h != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hover = pressed = null;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { pressed = HitTest(e.Location); showFocus = false; Invalidate(); }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        var was = pressed;
        pressed = null;
        Invalidate();
        if (e.Button == MouseButtons.Left && was != null && was == HitTest(e.Location)) Activate(was);
        base.OnMouseUp(e);
    }

    void Activate(string id)
    {
        switch (id)
        {
            case "close": Close(); break;
            case "slabA": app.Lock(false); break;
            case "slabB": app.Lock(true); break;
            case "timer": ShowTimerMenu(); break;
            case "multimedia": app.SetMultimedia(!app.Settings.Multimedia); break;
            case "sonidos": app.SetSounds(!app.Settings.Sonidos); break;
            case "autostart": app.SetAutostart(!Autostart.Enabled); break;
            case "tema-auto": app.SetTheme("auto"); break;
            case "tema-claro": app.SetTheme("claro"); break;
            case "tema-oscuro": app.SetTheme("oscuro"); break;
        }
    }

    void ShowTimerMenu()
    {
        var r = hits.First(h => h.Id == "timer").Rect;
        var menu = app.BuildTimerMenu();
        menu.Show(this, new Point((int)r.X, (int)r.Bottom - 3));
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Tab:
            case Keys.Tab | Keys.Shift:
                showFocus = true;
                int n = FocusOrder.Length;
                focus = (keyData & Keys.Shift) != 0 ? (focus <= 0 ? n - 1 : focus - 1) : (focus + 1) % n;
                Invalidate();
                return true;
            case Keys.Enter:
            case Keys.Space:
                if (focus >= 0) { Activate(FocusOrder[focus]); return true; }
                break;
            case Keys.Escape:
                Close();
                return true;
        }
        return base.ProcessDialogKey(keyData);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Tab or (Keys.Tab | Keys.Shift) || base.IsInputKey(keyData);

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Cerrar la ventana no cierra KeySpa: queda en la bandeja.
        if (e.CloseReason == CloseReason.UserClosing && app.TrayAvailable)
        {
            e.Cancel = true;
            Hide();
            app.WindowHidden();
        }
        base.OnFormClosing(e);
    }
}
