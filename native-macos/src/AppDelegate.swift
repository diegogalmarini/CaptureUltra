import Cocoa
import Carbon

final class AppDelegate: NSObject, NSApplicationDelegate {
    private var config = AppConfig.load()
    private var statusItem: NSStatusItem!
    private var overlay: OverlayCoordinator!
    private var transcriptionWin: TranscriptionWindowController?
    private var hotKeyRef: EventHotKeyRef?
    private var appVersion: String {
        return Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "1.1.3"
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)
        I18n.setLanguage(config.resolvedUiLanguage())

        overlay = OverlayCoordinator(config: config)
        overlay.onFinishedCopy = { _ in }
        overlay.onFinishedSave = { _ in }
        overlay.onCancelled = { }
        overlay.onTranscribeRequested = { [weak self] cg in
            guard let self = self else { return }
            let outcome = OcrEngineLocal.transcribe(cg, languageTag: self.config.ocrLanguage)
            var copied = false
            if !outcome.text.isEmpty && self.config.ocrAutoCopy {
                NSPasteboard.general.clearContents()
                NSPasteboard.general.setString(outcome.text, forType: .string)
                copied = true
            }
            self.transcriptionWin?.close()
            let tc = TranscriptionWindowController(config: self.config, sourceImage: cg, outcome: outcome, autoCopied: copied)
            tc.onSelectNewRegion = { [weak self] in
                DispatchQueue.main.asyncAfter(deadline: .now() + 0.18) {
                    self?.triggerCapture(autoTranscribe: true)
                }
            }
            self.transcriptionWin = tc
            NSApp.activate(ignoringOtherApps: true)
            tc.showWindow(nil)
        }

        setupMenuBar()
        registerGlobalHotkey()

        if CommandLine.arguments.contains("--capture") {
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.2) { self.triggerCapture(autoTranscribe: false) }
        }
    }

    private func setupMenuBar() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        rebuildMenu()
    }

    private func rebuildMenu() {
        I18n.setLanguage(config.resolvedUiLanguage())
        if let btn = statusItem.button {
            if let img = NSApp.applicationIconImage?.copy() as? NSImage {
                img.size = NSSize(width: 18, height: 18)
                btn.image = img
            } else {
                btn.title = "CU"
            }
            btn.toolTip = I18n.tf("tray_tip", appVersion as NSString)
        }

        let menu = NSMenu()
        menu.addItem(NSMenuItem(title: I18n.t("menu_new_capture"), action: #selector(menuCapture), keyEquivalent: ""))
        menu.addItem(NSMenuItem(title: I18n.t("menu_ocr"), action: #selector(menuOcr), keyEquivalent: ""))
        menu.addItem(NSMenuItem.separator())
        menu.addItem(NSMenuItem(title: I18n.t("menu_open_folder"), action: #selector(menuOpenFolder), keyEquivalent: ""))
        menu.addItem(NSMenuItem(title: I18n.t("menu_permissions"), action: #selector(menuPermissions), keyEquivalent: ""))

        let langItem = NSMenuItem(title: I18n.t("menu_language"), action: nil, keyEquivalent: "")
        let langSub = NSMenu(title: I18n.t("menu_language"))
        let activeUi = I18n.normalizeCode(config.resolvedUiLanguage())
        let langChoices: [(String, String)] = [
            ("auto", I18n.t("lang_auto_system")),
            ("en", "English"),
            ("es", "Español"),
            ("it", "Italiano"),
            ("fr", "Français"),
            ("de", "Deutsch"),
            ("pt", "Português")
        ]
        for (code, label) in langChoices {
            let sub = NSMenuItem(title: label, action: #selector(menuSelectLanguage(_:)), keyEquivalent: "")
            sub.representedObject = code
            sub.state = (activeUi == code) ? .on : .off
            sub.target = self
            langSub.addItem(sub)
        }
        langItem.submenu = langSub
        menu.addItem(langItem)

        menu.addItem(NSMenuItem.separator())
        menu.addItem(NSMenuItem(title: I18n.t("menu_support") + " \u{2665}", action: #selector(menuSupport), keyEquivalent: ""))
        let verItem = NSMenuItem(title: "CaptureUltra v\(appVersion)", action: nil, keyEquivalent: "")
        verItem.isEnabled = false
        menu.addItem(verItem)
        menu.addItem(NSMenuItem(title: I18n.t("menu_quit"), action: #selector(menuQuit), keyEquivalent: "q"))
        for item in menu.items {
            if item.action != nil { item.target = self }
        }
        statusItem.menu = menu
    }

    private func registerGlobalHotkey() {
        var eventType = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let ptr = Unmanaged.passUnretained(self).toOpaque()
        InstallEventHandler(GetApplicationEventTarget(), { _, _, userData in
            if let ud = userData {
                let me = Unmanaged<AppDelegate>.fromOpaque(ud).takeUnretainedValue()
                DispatchQueue.main.async { me.triggerCapture(autoTranscribe: false) }
            }
            return noErr
        }, 1, &eventType, ptr, nil)

        // Cmd + Shift + 6 (keyCode 22)
        let hkID = EventHotKeyID(signature: 0x43554C54, id: 1)
        RegisterEventHotKey(22, UInt32(cmdKey | shiftKey), hkID, GetApplicationEventTarget(), 0, &hotKeyRef)
    }

    private func triggerCapture(autoTranscribe: Bool) {
        if !CGPreflightScreenCaptureAccess() {
            CGRequestScreenCaptureAccess()
            let alert = NSAlert()
            alert.messageText = I18n.t("perm_title")
            alert.informativeText = I18n.t("perm_body")
            alert.addButton(withTitle: I18n.t("perm_ok"))
            NSApp.activate(ignoringOtherApps: true)
            alert.runModal()
            return
        }
        overlay.showCapture(autoTranscribe: autoTranscribe)
    }

    @objc private func menuCapture() { triggerCapture(autoTranscribe: false) }
    @objc private func menuOcr() { triggerCapture(autoTranscribe: true) }
    @objc private func menuOpenFolder() {
        let dir = config.resolvedSaveDir()
        try? FileManager.default.createDirectory(atPath: dir, withIntermediateDirectories: true)
        NSWorkspace.shared.open(URL(fileURLWithPath: dir))
    }
    @objc private func menuPermissions() {
        CGRequestScreenCaptureAccess()
        if let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_ScreenCapture") {
            NSWorkspace.shared.open(url)
        }
    }
    @objc private func menuSelectLanguage(_ sender: NSMenuItem) {
        let code = (sender.representedObject as? String) ?? "auto"
        config.uiLanguage = code
        config.save()
        I18n.setLanguage(code)
        rebuildMenu()
        overlay.refreshLocale()
    }
    @objc private func menuSupport() {
        if let url = URL(string: "https://captureultra.com/#support") { NSWorkspace.shared.open(url) }
    }
    @objc private func menuQuit() { NSApp.terminate(nil) }
}
