using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace KeySpa;

/// <summary>Colores del sistema de diseño de noamdan.com.</summary>
internal sealed record Theme(Color Bg, Color Panel, Color Ink, Color Mute, Color Cobalt, Color OnCobalt, Color Hair, bool Dark)
{
    public static readonly Theme Light = new(
        Hex("#dcdcd7"), Hex("#ecece8"), Hex("#000000"), Hex("#3f3f3a"),
        Hex("#1f3fe0"), Hex("#ffffff"), Color.FromArgb(41, 0, 0, 0), false);

    public static readonly Theme DarkTheme = new(
        Hex("#141413"), Hex("#1e1e1c"), Hex("#edede8"), Hex("#bdbdb4"),
        Hex("#93a6ff"), Hex("#000000"), Color.FromArgb(36, 255, 255, 255), true);

    // La cortina es siempre negra, igual que en Linux.
    public static readonly Color Black = Color.Black;
    public static readonly Color Concrete = Hex("#dcdcd7");
    public static readonly Color CobaltLight = Hex("#1f3fe0");

    public static string? Forced;   // "claro" / "oscuro" desde la línea de comandos (--tema)

    /// <summary>--tema / KEYSPA_THEME (para capturas) &gt; ajuste «Apariencia» &gt; Windows.</summary>
    public static Theme For(string tema) => PrefersDark(tema) ? DarkTheme : Light;

    public static bool PrefersDark(string tema = "auto")
    {
        var forced = (Forced ?? Environment.GetEnvironmentVariable("KEYSPA_THEME") ?? "").ToLowerInvariant();
        if (forced is "dark" or "oscuro") return true;
        if (forced is "light" or "claro") return false;
        if (tema == "oscuro") return true;
        if (tema == "claro") return false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    public static Color Hex(string h) => ColorTranslator.FromHtml(h);
    public static Color Alpha(Color c, double a) => Color.FromArgb((int)Math.Round(255 * a), c);
}

/// <summary>
/// Heebo 900 (titulares) e IBM Plex Mono (etiquetas), embebidas en el .exe.
/// Se registran para GDI+ (PrivateFontCollection) y para GDI (AddFontMemResourceEx),
/// así también los menús, que miden con GDI, usan las mismas letras.
/// </summary>
internal static class Fonts
{
    static readonly PrivateFontCollection Collection = new();
    static FontFamily? black, medium, mono, monoMedium;
    static readonly Dictionary<(string, float, FontStyle), Font> Cache = new();

    public static readonly List<string> Report = new();

    public static void Load()
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.StartsWith("fonts.") && n.EndsWith(".ttf")))
        {
            try
            {
                using var s = asm.GetManifestResourceStream(name)!;
                var data = new byte[s.Length];
                s.ReadExactly(data);
                // La memoria queda reservada mientras viva la app (GDI+ la necesita).
                IntPtr mem = Marshal.AllocCoTaskMem(data.Length);
                Marshal.Copy(data, 0, mem, data.Length);
                int before = Collection.Families.Length;
                Collection.AddMemoryFont(mem, data.Length);
                Native.AddFontMemResourceEx(mem, (uint)data.Length, IntPtr.Zero, out uint n);
                Report.Add($"{name}: {data.Length} bytes, familias {before} -> {Collection.Families.Length}, gdi {n}");
            }
            catch (Exception e) { Report.Add($"{name}: {e.Message}"); /* se usan las letras de Windows */ }
        }
        foreach (var f in Collection.Families)
        {
            Report.Add($"familia: {f.Name} regular={f.IsStyleAvailable(FontStyle.Regular)} bold={f.IsStyleAvailable(FontStyle.Bold)}");
            // Windows puede agregar el estilo al nombre («Heebo Black Black»): se compara por el comienzo.
            string n = f.Name;
            if (n.StartsWith("Heebo Black")) black = f;
            else if (n.StartsWith("Heebo Medium")) medium = f;
            else if (n.StartsWith("IBM Plex Mono Medium")) monoMedium = f;
            else if (n.StartsWith("IBM Plex Mono")) mono = f;
        }
    }

    /// <summary>Heebo 900, en píxeles.</summary>
    public static Font Display(float px) => Get(black, "Segoe UI Black", px, FontStyle.Regular, FontStyle.Bold);
    /// <summary>Heebo 500 (texto corrido).</summary>
    public static Font Body(float px) => Get(medium, "Segoe UI Semibold", px, FontStyle.Regular, FontStyle.Regular);
    /// <summary>IBM Plex Mono Medium.</summary>
    public static Font Mono(float px) => Get(monoMedium, "Consolas", px, FontStyle.Regular, FontStyle.Regular);
    /// <summary>IBM Plex Mono Bold.</summary>
    public static Font MonoBold(float px) => Get(mono, "Consolas", px, FontStyle.Bold, FontStyle.Bold);

    static Font Get(FontFamily? fam, string fallback, float px, FontStyle style, FontStyle fallbackStyle)
    {
        px = MathF.Round(px * 4) / 4;
        var key = (fam?.Name ?? fallback, px, style);
        if (Cache.TryGetValue(key, out var f)) return f;
        f = fam != null && fam.IsStyleAvailable(style)
            ? new Font(fam, px, style, GraphicsUnit.Pixel)
            : new Font(fallback, px, fallbackStyle, GraphicsUnit.Pixel);
        Cache[key] = f;
        return f;
    }
}

/// <summary>Ayudas de dibujo: texto alineado a la línea base, con interletrado.</summary>
internal static class Draw
{
    static readonly StringFormat Typo = CreateTypo();

    static StringFormat CreateTypo()
    {
        var sf = (StringFormat)StringFormat.GenericTypographic.Clone();
        sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        return sf;
    }

    public static void Setup(Graphics g, bool big = false)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = big ? TextRenderingHint.AntiAlias : TextRenderingHint.AntiAliasGridFit;
    }

    static float Ascent(Font f)
    {
        var fam = f.FontFamily;
        return f.Size * fam.GetCellAscent(f.Style) / fam.GetEmHeight(f.Style);
    }

    /// <summary>Altura de las mayúsculas, aproximada (Heebo y Plex rondan 0,7 em).</summary>
    public static float Cap(Font f) => f.Size * 0.70f;

    public static float Width(Graphics g, string s, Font f, float tracking = 0)
    {
        if (s.Length == 0) return 0;
        float w = g.MeasureString(s, f, PointF.Empty, Typo).Width;
        return w + tracking * (s.Length - 1);
    }

    /// <summary>Dibuja s con su línea base en y. Devuelve el ancho.</summary>
    public static float Text(Graphics g, string s, Font f, Color c, float x, float baseline, float tracking = 0)
    {
        using var b = new SolidBrush(c);
        float top = baseline - Ascent(f);
        if (tracking == 0)
        {
            g.DrawString(s, f, b, x, top, Typo);
            return Width(g, s, f);
        }
        // Interletrado negativo como en noamdan.com: letra por letra.
        float cx = x;
        for (int i = 0; i < s.Length; i++)
        {
            string ch = s[i].ToString();
            g.DrawString(ch, f, b, cx, top, Typo);
            float adv = g.MeasureString(s[..(i + 1)], f, PointF.Empty, Typo).Width
                      - (i == 0 ? 0 : g.MeasureString(s[..i], f, PointF.Empty, Typo).Width);
            cx += adv + tracking;
        }
        return cx - tracking - x;
    }

    /// <summary>Texto centrado verticalmente (por las mayúsculas) en una caja.</summary>
    public static float TextMid(Graphics g, string s, Font f, Color c, float x, float midY, float tracking = 0)
        => Text(g, s, f, c, x, midY + Cap(f) / 2, tracking);

    public static void Fill(Graphics g, Color c, RectangleF r)
    {
        using var b = new SolidBrush(c);
        g.FillRectangle(b, r);
    }

    /// <summary>Borde «tinta» por dentro del rectángulo (3 px en el diseño).</summary>
    public static void Border(Graphics g, Color c, RectangleF r, float w)
    {
        Fill(g, c, new RectangleF(r.X, r.Y, r.Width, w));
        Fill(g, c, new RectangleF(r.X, r.Bottom - w, r.Width, w));
        Fill(g, c, new RectangleF(r.X, r.Y, w, r.Height));
        Fill(g, c, new RectangleF(r.Right - w, r.Y, w, r.Height));
    }

    public static Bitmap? AppIcon()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("keyspa-512.png");
        return s == null ? null : new Bitmap(s);
    }

    public static Icon AppIconIco(Size size)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("keyspa.ico")!;
        return new Icon(s, size);
    }
}
