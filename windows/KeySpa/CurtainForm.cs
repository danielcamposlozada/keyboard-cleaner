using static KeySpa.Native;

namespace KeySpa;

/// <summary>
/// Cortina negra a pantalla completa (una por monitor), con la misma
/// composición que en Linux: ícono + «KEYSPA — MODO LIMPIEZA», titular
/// enorme en Heebo 900, regla, CTRL + U en cobalto y la cuenta regresiva.
///
/// Foco, a propósito: la cortina del monitor principal SÍ toma el foco al
/// bloquear (así, si algo se escapara, llegaría a la cortina y no a tu
/// documento) y al desbloquear KeySpa devuelve el foco a la ventana que
/// tenías antes. Las demás cortinas se muestran sin activarse.
/// </summary>
internal sealed class CurtainForm : Form
{
    // Medidas del diseño en píxeles lógicos (a 96 ppp), columna de 880.
    const float ColW = 880;

    readonly bool pointerLocked;
    readonly bool activate;
    readonly Func<int> secondsLeft;
    readonly Action onUnlock;
    readonly bool demo;
    bool hoverButton;
    bool allowClose;
    RectangleF buttonRect, countRect;
    string lastCount = "";

    public CurtainForm(Screen screen, bool pointerLocked, bool activate, Func<int> secondsLeft, Action onUnlock, bool demo)
    {
        this.pointerLocked = pointerLocked;
        this.activate = activate;
        this.secondsLeft = secondsLeft;
        this.onUnlock = onUnlock;
        this.demo = demo;
        Text = "KeySpa";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.Black;
        Bounds = screen.Bounds;
        DoubleBuffered = true;
        KeyPreview = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
    }

    protected override bool ShowWithoutActivation => !activate;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_TOPMOST;   // fuera de Alt + Tab, siempre encima
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SquareCorners(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (activate) { Activate(); SetForegroundWindow(Handle); }
    }

    public void CloseForGood()
    {
        allowClose = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Alt + F4 no cierra la cortina (igual las teclas están bloqueadas).
        if (!allowClose && !demo && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
        base.OnFormClosing(e);
    }

    /// <summary>Cada cuarto de segundo: actualiza el número y se asegura de seguir encima.</summary>
    public void Tick()
    {
        string c = Format(secondsLeft());
        if (c != lastCount) Invalidate(Rectangle.Inflate(Rectangle.Ceiling(countRect), 8, 8));
        SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    public static string Format(int secs) => $"{secs / 60}:{secs % 60:00}";

    protected override void OnPaint(PaintEventArgs e)
    {
        lastCount = Format(secondsLeft());
        Render(e.Graphics, ClientSize, DeviceDpi / 96f, pointerLocked, lastCount, hoverButton, out buttonRect, out countRect);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool h = !pointerLocked && buttonRect.Contains(e.Location);
        if (h != hoverButton)
        {
            hoverButton = h;
            Cursor = h ? Cursors.Hand : Cursors.Default;
            Invalidate(Rectangle.Inflate(Rectangle.Ceiling(buttonRect), 4, 4));
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (hoverButton) { hoverButton = false; Invalidate(); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (!pointerLocked && buttonRect.Contains(e.Location)) onUnlock();
        base.OnMouseClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Durante un bloqueo real las teclas no llegan aquí (las frena el gancho);
        // en el modo de demostración, Esc o Ctrl + U cierran la cortina.
        if (demo && (e.KeyCode == Keys.Escape || (e.Control && e.KeyCode == Keys.U))) onUnlock();
        base.OnKeyDown(e);
    }

    /// <summary>Dibuja la cortina completa (también la usa la exportación de capturas).</summary>
    public static void Render(Graphics g, Size size, float dpi, bool pointerLocked, string count, bool hover,
                              out RectangleF button, out RectangleF countBox)
    {
        Draw.Setup(g, big: true);
        g.Clear(Color.Black);

        float contentH = pointerLocked ? 660 : 712;
        float s = Math.Min(dpi, Math.Min(size.Width * 0.9f / ColW, size.Height * 0.92f / contentH));
        float x0 = (size.Width - ColW * s) / 2f;
        float y0 = (size.Height - contentH * s) / 2f;
        float X(float v) => x0 + v * s;
        float Y(float v) => y0 + v * s;

        Color paper = Theme.Concrete;
        Color paper85 = Theme.Alpha(paper, 0.85), paper70 = Theme.Alpha(paper, 0.7), paper50 = Theme.Alpha(paper, 0.5);

        // ícono + etiqueta
        using (var icon = Draw.AppIcon())
            if (icon != null) g.DrawImage(icon, X(0), Y(0), 72 * s, 72 * s);
        Draw.TextMid(g, "KEYSPA — MODO LIMPIEZA", Fonts.Mono(15 * s), paper70, X(88), Y(36), 0.6f * s);

        // titular
        var title = Fonts.Display(112 * s);
        string l1 = pointerLocked ? "Teclado y mouse" : "Teclado";
        Draw.Text(g, l1, title, paper, X(-4), Y(199), -5 * s);
        Draw.Text(g, pointerLocked ? "bloqueados." : "bloqueado.", title, paper, X(-4), Y(317), -5 * s);

        Draw.Text(g, "Ya puedes limpiar tranquilo: nada de lo que toques llega a la compu.",
                  Fonts.Body(26 * s), paper85, X(0), Y(386));

        // regla
        Draw.Fill(g, paper, new RectangleF(X(0), Y(445), ColW * s, 3 * s));

        // izquierda: cómo desbloquear
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Draw.TextMid(g, "PARA DESBLOQUEAR", Fonts.Mono(15 * s), paper70, X(0), Y(491), 0.6f * s);
        var chipFont = Fonts.MonoBold(26 * s);
        float chipTextW = Draw.Width(g, "CTRL + U", chipFont, 1 * s);
        var chip = new RectangleF(X(0), Y(517), chipTextW + 32 * s, 50 * s);
        Draw.Fill(g, Theme.CobaltLight, chip);
        Draw.TextMid(g, "CTRL + U", chipFont, Color.White, chip.X + 16 * s, chip.Y + chip.Height / 2, 1 * s);
        Draw.TextMid(g, "en cualquier momento", Fonts.Mono(20 * s), paper, chip.Right + 16 * s, chip.Y + chip.Height / 2);

        button = RectangleF.Empty;
        if (!pointerLocked)
        {
            var bf = Fonts.MonoBold(16 * s);
            float bw = Draw.Width(g, "DESBLOQUEAR", bf, 0.5f * s) + 54 * s;
            button = new RectangleF(X(0), Y(592), bw, 52 * s);
            if (hover) Draw.Fill(g, Theme.CobaltLight, button);
            Draw.Border(g, hover ? Theme.CobaltLight : paper, button, 3 * s);
            Draw.TextMid(g, "DESBLOQUEAR", bf, hover ? Color.White : paper, button.X + 27 * s, button.Y + button.Height / 2, 0.5f * s);
        }

        // derecha: cuenta regresiva
        var lab = Fonts.Mono(15 * s);
        string rl = "SE DESBLOQUEA SOLO EN";
        Draw.TextMid(g, rl, lab, paper70, X(ColW) - Draw.Width(g, rl, lab, 0.6f * s), Y(491), 0.6f * s);
        var cf = Fonts.MonoBold(72 * s);
        float cw = Draw.Width(g, count, cf, -2 * s);
        countBox = new RectangleF(X(ColW) - Math.Max(cw, 200 * s), Y(554) - 40 * s, Math.Max(cw, 200 * s), 80 * s);
        Draw.Fill(g, Color.Black, countBox);
        Draw.TextMid(g, count, cf, paper, X(ColW) - cw, Y(554), -2 * s);

        // nota
        float noteY = pointerLocked ? 647 : 701;
        Draw.TextMid(g, "Ningún programa recibe lo que se teclea mientras tanto.", Fonts.Mono(13 * s), paper50, X(0), Y(noteY));
    }
}
