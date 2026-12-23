namespace KeySpa;

/// <summary>
/// Menús (bandeja y desplegable del temporizador) con el sistema de diseño:
/// panel claro, borde de tinta de 3 px, esquinas rectas, IBM Plex Mono y
/// resaltado cobalto. Las casillas son cuadrados, como en Linux.
/// </summary>
internal sealed class MenuRenderer : ToolStripRenderer
{
    readonly Theme t;
    readonly float s;

    public MenuRenderer(Theme t, float scale) { this.t = t; s = scale; }

    public static ContextMenuStrip Create(Theme t, float scale)
    {
        var m = new ContextMenuStrip
        {
            Renderer = new MenuRenderer(t, scale),
            ShowCheckMargin = true,
            ShowImageMargin = false,
            Font = Fonts.Mono(13 * scale),
            Padding = new Padding((int)(3 * scale), (int)(6 * scale), (int)(3 * scale), (int)(6 * scale)),
            DropShadowEnabled = false,
        };
        return m;
    }

    public static ToolStripMenuItem Item(string text, float scale, EventHandler? click = null, string? kind = null, bool on = false)
    {
        var it = new ToolStripMenuItem(text) { Tag = kind, Checked = on, Padding = new Padding(0, (int)(7 * scale), (int)(18 * scale), (int)(7 * scale)) };
        if (click != null) it.Click += click;
        return it;
    }

    public static void Style(ToolStripDropDownMenu dd, Theme t, float scale)
    {
        dd.Renderer = new MenuRenderer(t, scale);
        dd.ShowCheckMargin = true;
        dd.ShowImageMargin = false;
        dd.Font = Fonts.Mono(13 * scale);
        dd.Padding = new Padding((int)(3 * scale), (int)(6 * scale), (int)(3 * scale), (int)(6 * scale));
        dd.DropShadowEnabled = false;
    }

    // (Sin Graphics.Clear: este método también se llama para pintar el fondo de cada elemento.)
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        => Draw.Fill(e.Graphics, t.Panel, e.AffectedBounds);

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        => Draw.Border(e.Graphics, t.Ink, new RectangleF(0, 0, e.ToolStrip.Width, e.ToolStrip.Height), MathF.Round(3 * s));

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.Item.Selected && e.Item.Enabled)
        {
            // El resaltado no tapa el borde de tinta aunque el elemento llegue al canto.
            float b = MathF.Round(3 * s);
            float left = Math.Max(0, b - e.Item.Bounds.X);
            float right = Math.Max(0, e.Item.Bounds.Right - ((e.ToolStrip?.Width ?? e.Item.Bounds.Right) - b));
            Draw.Fill(e.Graphics, t.Cobalt, new RectangleF(left, 0, e.Item.Width - left - right, e.Item.Height));
        }
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int y = e.Item.Height / 2;
        Draw.Fill(e.Graphics, t.Hair, new RectangleF(0, y, e.Item.Width, Math.Max(1, MathF.Round(s))));
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        var g = e.Graphics;
        Draw.Setup(g);
        bool sel = e.Item.Selected && e.Item.Enabled;
        Color fg = !e.Item.Enabled ? t.Mute : sel ? t.OnCobalt : t.Ink;
        float mid = e.Item.Height / 2f;
        if (e.Item.Tag is "check" or "radio" && e.Item is ToolStripMenuItem mi)
        {
            float box = 14 * s, x = e.TextRectangle.X - box - 9 * s;
            var r = new RectangleF(x, mid - box / 2, box, box);
            if (mi.Checked) Draw.Fill(g, sel ? t.OnCobalt : t.Cobalt, r);
            Draw.Border(g, sel ? t.OnCobalt : t.Ink, r, MathF.Round(2 * s));
        }
        Draw.TextMid(g, e.Text ?? "", e.TextFont ?? Fonts.Mono(13 * s), fg, e.TextRectangle.X, mid);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        bool sel = e.Item?.Selected == true;
        using var b = new SolidBrush(sel ? t.OnCobalt : t.Ink);
        var r = e.ArrowRectangle;
        float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, d = 4 * s;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.FillPolygon(b, new[] { new PointF(cx - d / 2, cy - d), new PointF(cx + d, cy), new PointF(cx - d / 2, cy + d) });
    }
}
