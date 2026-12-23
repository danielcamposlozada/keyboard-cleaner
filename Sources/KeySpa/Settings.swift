import AppKit

enum Settings {
    private static let defaults = UserDefaults.standard

    /// Auto-unlock choices, in seconds. There is deliberately no "never":
    /// the timer is the safety net if the unlock chord ever fails.
    static let autoUnlockChoices: [Int] = [30, 60, 120, 300, 600]

    static var autoUnlockSeconds: Int {
        get {
            let v = defaults.integer(forKey: "autoUnlockSeconds")
            return autoUnlockChoices.contains(v) ? v : 120
        }
        set { defaults.set(newValue, forKey: "autoUnlockSeconds") }
    }

    static var blockSystemKeys: Bool {
        get { defaults.object(forKey: "blockSystemKeys") as? Bool ?? true }
        set { defaults.set(newValue, forKey: "blockSystemKeys") }
    }

    static var playSounds: Bool {
        get { defaults.object(forKey: "playSounds") as? Bool ?? true }
        set { defaults.set(newValue, forKey: "playSounds") }
    }

    /// Apariencia: "auto" (follows macOS), "claro" (light) or "oscuro" (dark).
    static let themes: [(key: String, title: String)] = [
        ("auto", "Automático (como el sistema)"),
        ("claro", "Claro"),
        ("oscuro", "Oscuro"),
    ]

    static var theme: String {
        get {
            let v = defaults.string(forKey: "tema") ?? "auto"
            return themes.contains { $0.key == v } ? v : "auto"
        }
        set { defaults.set(newValue, forKey: "tema") }
    }

    static func themeName(_ key: String) -> String {
        key == "claro" ? "Claro" : (key == "oscuro" ? "Oscuro" : "Automático")
    }

    /// nil follows the system. KEYSPA_THEME (light/dark/claro/oscuro) wins, for screenshots.
    @MainActor static var appearance: NSAppearance? {
        let forced = (ProcessInfo.processInfo.environment["KEYSPA_THEME"] ?? "").lowercased()
        let key: String
        switch forced {
        case "dark", "oscuro": key = "oscuro"
        case "light", "claro": key = "claro"
        default: key = theme
        }
        switch key {
        case "claro": return NSAppearance(named: .aqua)
        case "oscuro": return NSAppearance(named: .darkAqua)
        default: return nil
        }
    }

    /// Brings the settings over from the app's previous name ("Keyboard Cleaner").
    static func migrateFromKeyboardCleaner() {
        let flag = "migratedFromKeyboardCleaner"
        guard !defaults.bool(forKey: flag),
              let old = UserDefaults(suiteName: "io.github.danielcamposlozada.KeyboardCleaner")
        else { return }
        for key in ["autoUnlockSeconds", "blockSystemKeys", "playSounds"]
        where defaults.object(forKey: key) == nil {
            if let value = old.object(forKey: key) { defaults.set(value, forKey: key) }
        }
        defaults.set(true, forKey: flag)
    }

    static func label(forSeconds s: Int) -> String {
        s < 60 ? "\(s) segundos" : (s == 60 ? "1 minuto" : "\(s / 60) minutos")
    }
}
