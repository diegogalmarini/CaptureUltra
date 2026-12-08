import Cocoa

final class TranscriptionWindowController: NSWindowController, NSTextViewDelegate {
    private var config: AppConfig
    private var sourceImage: CGImage?
    private let statusBadge = NSTextField(labelWithString: "")
    private let langPopup = NSPopUpButton(frame: .zero, pullsDown: false)
    private let textView = NSTextView(frame: .zero)
    private let detectedBadge = NSTextField(labelWithString: "")
    private let countLabel = NSTextField(labelWithString: "")
    private let btnCopy = NSButton(title: I18n.t("btn_copy_text"), target: nil, action: nil)
    private var langTags: [String] = ["auto"]

    var onSelectNewRegion: (() -> Void)?

    init(config: AppConfig, sourceImage: CGImage, outcome: OcrOutcome, autoCopied: Bool) {
        self.config = config
        self.sourceImage = sourceImage

        let win = NSWindow(
            contentRect: NSRect(x: 0, y: 0, width: 800, height: 450),
            styleMask: [.titled, .closable, .resizable],
            backing: .buffered,
            defer: false
        )
        win.title = I18n.t("ocr_win_title")
        win.appearance = NSAppearance(named: .aqua)
        win.minSize = NSSize(width: 640, height: 360)
        win.center()
        super.init(window: win)
        buildUI()
        applyOutcome(outcome, copied: autoCopied)
    }
    required init?(coder: NSCoder) { fatalError() }

    private func buildUI() {
        guard let content = window?.contentView else { return }
        content.wantsLayer = true
        content.layer?.backgroundColor = NSColor(srgbRed: 250/255, green: 248/255, blue: 246/255, alpha: 1).cgColor

        statusBadge.font = NSFont.boldSystemFont(ofSize: 12)
        statusBadge.textColor = NSColor(srgbRed: 154/255, green: 52/255, blue: 18/255, alpha: 1)
        statusBadge.backgroundColor = NSColor(srgbRed: 1, green: 237/255, blue: 213/255, alpha: 1)
        statusBadge.isBezeled = false
        statusBadge.drawsBackground = true
        statusBadge.translatesAutoresizingMaskIntoConstraints = false

        langPopup.translatesAutoresizingMaskIntoConstraints = false
        langPopup.addItem(withTitle: I18n.t("ocr_auto_short"))
        for info in OcrEngineLocal.availableLanguages() {
            langPopup.addItem(withTitle: "\(info.name) (\(info.tag))")
            langTags.append(info.tag)
        }
        if let idx = langTags.firstIndex(where: { $0.caseInsensitiveCompare(config.ocrLanguage) == .orderedSame }) {
            langPopup.selectItem(at: idx)
        }

        let btnRetry = NSButton(title: I18n.t("btn_retranscribe"), target: self, action: #selector(retranscribeClicked))
        btnRetry.bezelStyle = .rounded
        btnRetry.translatesAutoresizingMaskIntoConstraints = false

        let btnNewZone = NSButton(title: I18n.t("btn_new_ocr_zone"), target: self, action: #selector(newZoneClicked))
        btnNewZone.bezelStyle = .rounded
        btnNewZone.translatesAutoresizingMaskIntoConstraints = false

        let scroll = NSScrollView()
        scroll.hasVerticalScroller = true
        scroll.borderType = .bezelBorder
        scroll.translatesAutoresizingMaskIntoConstraints = false
        textView.isEditable = true
        textView.isRichText = false
        textView.font = NSFont.systemFont(ofSize: 14)
        textView.textContainerInset = NSSize(width: 8, height: 8)
        textView.delegate = self
        scroll.documentView = textView

        detectedBadge.font = NSFont.boldSystemFont(ofSize: 11.5)
        detectedBadge.textColor = NSColor(srgbRed: 63/255, green: 63/255, blue: 70/255, alpha: 1)
        detectedBadge.translatesAutoresizingMaskIntoConstraints = false

        countLabel.font = NSFont.systemFont(ofSize: 11.5)
        countLabel.textColor = .secondaryLabelColor
        countLabel.translatesAutoresizingMaskIntoConstraints = false

        let btnSave = NSButton(title: I18n.t("btn_save_txt"), target: self, action: #selector(saveTxtClicked))
        btnSave.bezelStyle = .rounded
        btnSave.translatesAutoresizingMaskIntoConstraints = false

        btnCopy.target = self
        btnCopy.action = #selector(copyClicked)
        btnCopy.bezelStyle = .rounded
        btnCopy.keyEquivalent = "\r"
        btnCopy.contentTintColor = NSColor(srgbRed: 242/255, green: 92/255, blue: 5/255, alpha: 1)
        btnCopy.translatesAutoresizingMaskIntoConstraints = false

        let btnClose = NSButton(title: I18n.t("btn_close"), target: self, action: #selector(closeClicked))
        btnClose.bezelStyle = .rounded
        btnClose.translatesAutoresizingMaskIntoConstraints = false

        for v: NSView in [statusBadge, langPopup, btnRetry, btnNewZone, scroll, detectedBadge, countLabel, btnSave, btnCopy, btnClose] {
            content.addSubview(v)
        }

        NSLayoutConstraint.activate([
            statusBadge.topAnchor.constraint(equalTo: content.topAnchor, constant: 16),
            statusBadge.leadingAnchor.constraint(equalTo: content.leadingAnchor, constant: 16),

            btnNewZone.centerYAnchor.constraint(equalTo: statusBadge.centerYAnchor),
            btnNewZone.trailingAnchor.constraint(equalTo: content.trailingAnchor, constant: -16),

            btnRetry.centerYAnchor.constraint(equalTo: statusBadge.centerYAnchor),
            btnRetry.trailingAnchor.constraint(equalTo: btnNewZone.leadingAnchor, constant: -8),

            langPopup.centerYAnchor.constraint(equalTo: statusBadge.centerYAnchor),
            langPopup.trailingAnchor.constraint(equalTo: btnRetry.leadingAnchor, constant: -8),
            langPopup.widthAnchor.constraint(equalToConstant: 190),

            scroll.topAnchor.constraint(equalTo: statusBadge.bottomAnchor, constant: 14),
            scroll.leadingAnchor.constraint(equalTo: content.leadingAnchor, constant: 16),
            scroll.trailingAnchor.constraint(equalTo: content.trailingAnchor, constant: -16),
            scroll.bottomAnchor.constraint(equalTo: btnCopy.topAnchor, constant: -12),

            detectedBadge.centerYAnchor.constraint(equalTo: btnCopy.centerYAnchor),
            detectedBadge.leadingAnchor.constraint(equalTo: content.leadingAnchor, constant: 16),

            countLabel.centerYAnchor.constraint(equalTo: btnCopy.centerYAnchor),
            countLabel.leadingAnchor.constraint(equalTo: detectedBadge.trailingAnchor, constant: 10),

            btnClose.bottomAnchor.constraint(equalTo: content.bottomAnchor, constant: -14),
            btnClose.trailingAnchor.constraint(equalTo: content.trailingAnchor, constant: -16),

            btnCopy.centerYAnchor.constraint(equalTo: btnClose.centerYAnchor),
            btnCopy.trailingAnchor.constraint(equalTo: btnClose.leadingAnchor, constant: -8),

            btnSave.centerYAnchor.constraint(equalTo: btnClose.centerYAnchor),
            btnSave.trailingAnchor.constraint(equalTo: btnCopy.leadingAnchor, constant: -8)
        ])
    }

    private func applyOutcome(_ outcome: OcrOutcome, copied: Bool) {
        let clean = outcome.text.trimmingCharacters(in: .whitespacesAndNewlines)
        textView.string = clean
        if clean.isEmpty {
            statusBadge.stringValue = I18n.t("ocr_no_text")
            detectedBadge.stringValue = ""
        } else {
            statusBadge.stringValue = copied ? I18n.t("ocr_copied_badge") : I18n.t("ocr_done_badge")
            let prefix = outcome.autoDetected ? I18n.t("ocr_detected") : I18n.t("ocr_language")
            detectedBadge.stringValue = "\(prefix): \(outcome.languageName)"
        }
        updateCountsAndButton()
    }

    private func updateCountsAndButton() {
        let txt = textView.string.trimmingCharacters(in: .whitespacesAndNewlines)
        if txt.isEmpty {
            countLabel.stringValue = I18n.tf("ocr_counts", 0, 0)
        } else {
            let words = txt.components(separatedBy: .whitespacesAndNewlines).filter { !$0.isEmpty }.count
            countLabel.stringValue = I18n.tf("ocr_counts", words, txt.count)
        }
        btnCopy.title = textView.selectedRange().length > 0 ? I18n.t("btn_copy_sel") : I18n.t("btn_copy_text")
    }

    func textViewDidChangeSelection(_ notification: Notification) {
        updateCountsAndButton()
    }

    func textDidChange(_ notification: Notification) {
        updateCountsAndButton()
    }

    @objc private func retranscribeClicked() {
        guard let img = sourceImage else { return }
        let idx = max(0, min(langPopup.indexOfSelectedItem, langTags.count - 1))
        let tag = langTags[idx]
        config.ocrLanguage = tag
        config.save()
        let out = OcrEngineLocal.transcribe(img, languageTag: tag)
        var copied = false
        if !out.text.isEmpty && config.ocrAutoCopy {
            NSPasteboard.general.clearContents()
            NSPasteboard.general.setString(out.text, forType: .string)
            copied = true
        }
        applyOutcome(out, copied: copied)
    }

    @objc private func newZoneClicked() {
        window?.close()
        onSelectNewRegion?()
    }

    @objc private func copyClicked() {
        let range = textView.selectedRange()
        let full = textView.string as NSString
        let payload = range.length > 0 && range.upperBound <= full.length ? full.substring(with: range) : textView.string
        if !payload.isEmpty {
            NSPasteboard.general.clearContents()
            NSPasteboard.general.setString(payload, forType: .string)
        }
        btnCopy.title = I18n.t("btn_copied")
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.2) { [weak self] in
            self?.updateCountsAndButton()
        }
    }

    @objc private func saveTxtClicked() {
        let sp = NSSavePanel()
        sp.title = I18n.t("dlg_save_txt_title")
        let df = DateFormatter()
        df.dateFormat = "yyyy-MM-dd_HH-mm-ss"
        sp.nameFieldStringValue = "\(I18n.t("file_prefix_transcript"))\(df.string(from: Date())).txt"
        sp.directoryURL = URL(fileURLWithPath: config.resolvedSaveDir())
        sp.canCreateDirectories = true
        if sp.runModal() == .OK, let url = sp.url {
            try? FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
            try? textView.string.write(to: url, atomically: true, encoding: .utf8)
        }
    }

    @objc private func closeClicked() {
        window?.close()
    }
}
