import AppKit

/// Full-screen "cleaning mode" curtain shown on every display while locked.
/// Styled after the noamdan.com design system: pure black, concrete text,
/// heavy display type, monospaced labels and a cobalt accent.
final class LockOverlay {
    private static let concrete = NSColor(srgbRed: 0xdc / 255.0, green: 0xdc / 255.0, blue: 0xd7 / 255.0, alpha: 1)
    private static let cobalt = NSColor(srgbRed: 0x1f / 255.0, green: 0x3f / 255.0, blue: 0xe0 / 255.0, alpha: 1)

    private var windows: [NSWindow] = []
    private var countdownLabels: [NSTextField] = []
    var onUnlockButton: (() -> Void)?

    func show(pointerLocked: Bool, secondsLeft: Int) {
        hide()
        for screen in NSScreen.screens {
            let window = NSWindow(
                contentRect: screen.frame,
                styleMask: .borderless,
                backing: .buffered,
                defer: false,
                screen: screen
            )
            window.level = .screenSaver
            window.backgroundColor = .black
            // The curtain is always black, whatever the Apariencia setting: keep its controls dark too.
            window.appearance = NSAppearance(named: .darkAqua)
            window.isOpaque = true
            window.hasShadow = false
            window.isReleasedWhenClosed = false
            window.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
            window.contentView = makeContent(pointerLocked: pointerLocked, isMain: screen == NSScreen.main)
            window.setFrame(screen.frame, display: true)
            window.orderFrontRegardless()
            windows.append(window)
        }
        update(secondsLeft: secondsLeft)
    }

    func update(secondsLeft: Int) {
        let text = String(format: "Se desbloquea solo en %d:%02d", secondsLeft / 60, secondsLeft % 60)
        countdownLabels.forEach { $0.stringValue = text }
    }

    func hide() {
        windows.forEach { $0.orderOut(nil) }
        windows.removeAll()
        countdownLabels.removeAll()
    }

    private func makeContent(pointerLocked: Bool, isMain: Bool) -> NSView {
        let root = NSView()
        let concrete = LockOverlay.concrete
        let cobalt = LockOverlay.cobalt

        let icon = NSImageView()
        let config = NSImage.SymbolConfiguration(pointSize: 96, weight: .heavy)
            .applying(.init(paletteColors: [concrete, cobalt]))
        icon.image = NSImage(systemSymbolName: "keyboard.badge.ellipsis", accessibilityDescription: nil)?
            .withSymbolConfiguration(config)
            ?? NSImage(systemSymbolName: "keyboard", accessibilityDescription: nil)?.withSymbolConfiguration(config)

        let kicker = label("KEYSPA — MODO LIMPIEZA", size: 13, weight: .medium,
                           color: concrete.withAlphaComponent(0.7))
        kicker.font = .monospacedSystemFont(ofSize: 13, weight: .medium)

        let title = label(pointerLocked ? "Teclado y trackpad bloqueados." : "Teclado bloqueado.",
                          size: 72, weight: .black, color: concrete)
        let subtitle = label("Ya puedes limpiar tranquilo.", size: 24, weight: .medium,
                             color: concrete.withAlphaComponent(0.85))

        let chord = label("  CONTROL + U  ", size: 26, weight: .bold, color: .white)
        chord.font = .monospacedSystemFont(ofSize: 26, weight: .bold)
        chord.drawsBackground = true
        chord.backgroundColor = cobalt
        let chordHint = label("PARA DESBLOQUEAR", size: 13, weight: .medium, color: concrete.withAlphaComponent(0.7))
        chordHint.font = .monospacedSystemFont(ofSize: 13, weight: .medium)

        let countdown = label("", size: 22, weight: .bold, color: concrete)
        countdown.font = .monospacedDigitSystemFont(ofSize: 22, weight: .bold)
        countdownLabels.append(countdown)

        let note = label("El botón de encendido / Touch ID no se bloquea.", size: 13, weight: .regular,
                         color: concrete.withAlphaComponent(0.5))
        note.font = .monospacedSystemFont(ofSize: 12, weight: .regular)

        var views: [NSView] = [icon, kicker, spacer(8), title, subtitle, spacer(24), chord, chordHint, spacer(8), countdown]
        if !pointerLocked {
            let button = NSButton(title: "Desbloquear", target: self, action: #selector(unlockClicked))
            button.bezelStyle = .rounded
            button.controlSize = .large
            button.bezelColor = cobalt
            views += [spacer(8), button]
        }
        views += [spacer(30), note]

        let stack = NSStackView(views: views)
        stack.orientation = .vertical
        stack.alignment = .centerX
        stack.spacing = 12
        stack.translatesAutoresizingMaskIntoConstraints = false
        root.addSubview(stack)
        NSLayoutConstraint.activate([
            stack.centerXAnchor.constraint(equalTo: root.centerXAnchor),
            stack.centerYAnchor.constraint(equalTo: root.centerYAnchor),
        ])
        return root
    }

    @objc private func unlockClicked() { onUnlockButton?() }

    private func label(_ text: String, size: CGFloat, weight: NSFont.Weight, color: NSColor) -> NSTextField {
        let l = NSTextField(labelWithString: text)
        l.font = .systemFont(ofSize: size, weight: weight)
        l.textColor = color
        l.alignment = .center
        return l
    }

    private func spacer(_ h: CGFloat) -> NSView {
        let v = NSView()
        v.heightAnchor.constraint(equalToConstant: h).isActive = true
        return v
    }
}
