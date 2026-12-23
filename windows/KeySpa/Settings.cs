using System.Media;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace KeySpa;

/// <summary>Ajustes en %APPDATA%\KeySpa\ajustes.json (mismas claves que en Linux).</summary>
internal sealed class Settings
{
    // No existe «nunca»: el temporizador es la red de seguridad.
    public static readonly int[] Choices = { 30, 60, 120, 300, 600 };

    public static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeySpa");
    static readonly string FilePath = Path.Combine(Dir, "ajustes.json");

    [JsonPropertyName("segundos")] public int Segundos { get; set; } = 120;
    [JsonPropertyName("multimedia")] public bool Multimedia { get; set; } = true;
    [JsonPropertyName("sonidos")] public bool Sonidos { get; set; } = true;
    [JsonPropertyName("avisoBandeja")] public bool AvisoBandeja { get; set; }
    /// <summary>Apariencia: "auto" (como Windows), "claro" u "oscuro".</summary>
    [JsonPropertyName("tema")] public string Tema { get; set; } = "auto";

    /// <summary>(clave, texto del menú, texto corto del botón)</summary>
    public static readonly (string Key, string Text, string Short)[] Themes =
    {
        ("auto", "Automático (como el sistema)", "AUTO"),
        ("claro", "Claro", "CLARO"),
        ("oscuro", "Oscuro", "OSCURO"),
    };

    public static string ThemeName(string t) => t switch { "claro" => "Claro", "oscuro" => "Oscuro", _ => "Automático" };

    public static Settings Load()
    {
        Settings s;
        try { s = JsonSerializer.Deserialize(File.ReadAllText(FilePath), SettingsJson.Default.Settings) ?? new(); }
        catch { s = new(); }
        if (!Choices.Contains(s.Segundos)) s.Segundos = 120;
        if (s.Tema is not ("auto" or "claro" or "oscuro")) s.Tema = "auto";
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, SettingsJson.Default.Settings));
        }
        catch (Exception e) { Log.Write("no se pudieron guardar los ajustes: " + e.Message); }
    }

    public static string Label(int s) => s < 60 ? $"{s} segundos" : s == 60 ? "1 minuto" : $"{s / 60} minutos";
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Settings))]
internal partial class SettingsJson : JsonSerializerContext { }

/// <summary>«Abrir al iniciar sesión»: valor KeySpa en HKCU\...\Run (sin admin).</summary>
internal static class Autostart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "KeySpa";

    static string Command => $"\"{Environment.ProcessPath}\" --oculto";

    public static bool Enabled
    {
        get
        {
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(RunKey);
                return k?.GetValue(Name) is string;
            }
            catch { return false; }
        }
        set
        {
            try
            {
                using var k = Registry.CurrentUser.CreateSubKey(RunKey);
                if (value) k.SetValue(Name, Command);
                else k.DeleteValue(Name, false);
            }
            catch (Exception e) { Log.Write("inicio automático: " + e.Message); }
        }
    }

    /// <summary>Si moviste el .exe portátil, el inicio automático apunta al lugar nuevo.</summary>
    public static void Refresh()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            if (k?.GetValue(Name) is string v && v != Command) Enabled = true;
        }
        catch { }
    }
}

internal static class Sounds
{
    static SoundPlayer? player;
    static readonly string Media = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");

    public static void Locked() => Play(SystemSounds.Asterisk, "Windows Hardware Insert.wav");
    public static void Unlocked() => Play(SystemSounds.Asterisk, "Windows Unlock.wav", "Windows Hardware Remove.wav");

    static void Play(SystemSound fallback, params string[] files)
    {
        try
        {
            foreach (var f in files)
            {
                var p = Path.Combine(Media, f);
                if (File.Exists(p))
                {
                    player?.Dispose();
                    player = new SoundPlayer(p);   // se guarda: si no, el sonido se corta
                    player.Play();
                    return;
                }
            }
            fallback.Play();
        }
        catch { }
    }
}

/// <summary>Registro mínimo (para pruebas y errores). Solo escribe si KEYSPA_LOG apunta a un archivo, o en errores.</summary>
internal static class Log
{
    static readonly object Gate = new();

    public static void Write(string line)
    {
        var path = Environment.GetEnvironmentVariable("KEYSPA_LOG");
        if (string.IsNullOrEmpty(path)) return;
        Append(path, line);
    }

    public static void Error(string line)
    {
        Write(line);
        Append(Path.Combine(Settings.Dir, "errores.log"), line);
    }

    static void Append(string path, string line)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
