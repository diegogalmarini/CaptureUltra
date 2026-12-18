import Cocoa

private final class GlassFrostBackdropView: NSView {
    override var isFlipped: Bool { return true }
    override func hitTest(_ point: NSPoint) -> NSView? { return nil }

    override func draw(_ dirtyRect: NSRect) {
        guard bounds.width > 2, bounds.height > 2 else { return }
        let bgRect = bounds
        if let grad = NSGradient(
            starting: NSColor(srgbRed: 1.0, green: 1.0, blue: 1.0, alpha: 0.90),
            ending: NSColor(srgbRed: 252/255, green: 245/255, blue: 238/255, alpha: 0.84)
        ) {
            grad.draw(in: bgRect, angle: 90)
        }
        let sheenRect = NSRect(x: 0, y: 0, width: bounds.width, height: max(14, bounds.height * 0.45))
        if let sheen = NSGradient(
            starting: NSColor(white: 1.0, alpha: 0.50),
            ending: NSColor(white: 1.0, alpha: 0.0)
        ) {
            sheen.draw(in: sheenRect, angle: 90)
        }
        let innerPath = NSBezierPath(roundedRect: bounds.insetBy(dx: 1.5, dy: 1.5), xRadius: 10.5, yRadius: 10.5)
        NSColor(white: 1.0, alpha: 0.92).setStroke()
        innerPath.lineWidth = 1.1
        innerPath.stroke()
    }
}

private final class LiquidGlassBarView: NSVisualEffectView {
    override var isFlipped: Bool { return true }
    private let frostBackdrop = GlassFrostBackdropView(frame: .zero)

    override init(frame frameRect: NSRect) {
        super.init(frame: frameRect)
        material = .popover
        blendingMode = .withinWindow
        state = .active
        appearance = NSAppearance(named: .aqua)
        wantsLayer = true
        layer?.cornerRadius = 12
        layer?.masksToBounds = true
        layer?.borderWidth = 1.1
        layer?.borderColor = NSColor(srgbRed: 28/255, green: 25/255, blue: 23/255, alpha: 0.24).cgColor
        frostBackdrop.frame = bounds
        frostBackdrop.autoresizingMask = [.width, .height]
        addSubview(frostBackdrop)
    }
    required init?(coder: NSCoder) { fatalError() }
}

private final class ToolGlyphButton: NSButton {
    var toolKind: ToolKind?
    var iconName: String = ""
    var iconTint: NSColor = NSColor(srgbRed: 24/255, green: 24/255, blue: 27/255, alpha: 1)
    var hoverTint: NSColor = NSColor(srgbRed: 242/255, green: 92/255, blue: 5/255, alpha: 1)
    var isSelectedTool: Bool = false { didSet { needsDisplay = true } }
    private var isHovered: Bool = false { didSet { needsDisplay = true } }
    var onRightClick: (() -> Void)?
    /// Solo en los tres iconos de privacidad: el modo que activa el botón.
    var blurMode: BlurKind?

    override init(frame frameRect: NSRect) {
        super.init(frame: frameRect)
        isBordered = false
        title = ""
        setButtonType(.momentaryChange)
    }
    required init?(coder: NSCoder) { fatalError() }

    override func updateTrackingAreas() {
        super.updateTrackingAreas()
        for area in trackingAreas {
            removeTrackingArea(area)
        }
        let ta = NSTrackingArea(rect: bounds, options: [.mouseEnteredAndExited, .activeAlways, .inVisibleRect], owner: self, userInfo: nil)
        addTrackingArea(ta)
    }

    override func mouseEntered(with event: NSEvent) {
        isHovered = true
        super.mouseEntered(with: event)
    }

    override func mouseExited(with event: NSEvent) {
        isHovered = false
        super.mouseExited(with: event)
    }

    override func rightMouseDown(with event: NSEvent) {
        if let cb = onRightClick {
            cb()
            return
        }
        super.rightMouseDown(with: event)
    }

    override func draw(_ dirtyRect: NSRect) {
        let r = bounds.insetBy(dx: 2, dy: 2)
        if isEnabled && isSelectedTool {
            let path = NSBezierPath(roundedRect: r, xRadius: 8.5, yRadius: 8.5)
            NSColor(srgbRed: 242/255, green: 92/255, blue: 5/255, alpha: 0.96).setFill()
            path.fill()
            NSColor(white: 1.0, alpha: 0.7).setStroke()
            path.lineWidth = 1
            path.stroke()
        } else if isEnabled && isHovered {
            let path = NSBezierPath(roundedRect: r, xRadius: 8.5, yRadius: 8.5)
            hoverTint.withAlphaComponent(0.14).setFill()
            path.fill()
            hoverTint.withAlphaComponent(0.45).setStroke()
            path.lineWidth = 1
            path.stroke()
        }

        let fg: NSColor
        if !isEnabled {
            fg = iconTint.withAlphaComponent(0.35)
        } else if isSelectedTool {
            fg = .white
        } else {
            fg = iconTint
        }

        guard let cg = NSGraphicsContext.current?.cgContext else { return }
        cg.saveGState()
        cg.setStrokeColor(fg.cgColor)
        cg.setFillColor(fg.cgColor)
        cg.setLineCap(.round)
        cg.setLineJoin(.round)
        let s: CGFloat = min(bounds.width, bounds.height)
        let ox = (bounds.width - s) / 2
        let oy = (bounds.height - s) / 2
        cg.translateBy(x: ox, y: oy)
        if isFlipped {
            cg.translateBy(x: 0, y: s)
            cg.scaleBy(x: 1, y: -1)
        }
        cg.setLineWidth(2.15)

        switch iconName {
        case "select":
            cg.move(to: CGPoint(x: s * 0.28, y: s * 0.80))
            cg.addLine(to: CGPoint(x: s * 0.28, y: s * 0.22))
            cg.addLine(to: CGPoint(x: s * 0.44, y: s * 0.38))
            cg.addLine(to: CGPoint(x: s * 0.56, y: s * 0.17))
            cg.addLine(to: CGPoint(x: s * 0.66, y: s * 0.22))
            cg.addLine(to: CGPoint(x: s * 0.54, y: s * 0.43))
            cg.addLine(to: CGPoint(x: s * 0.74, y: s * 0.43))
            cg.closePath()
            cg.strokePath()
        case "freehand":
            cg.move(to: CGPoint(x: s * 0.68, y: s * 0.80))
            cg.addLine(to: CGPoint(x: s * 0.80, y: s * 0.68))
            cg.addLine(to: CGPoint(x: s * 0.36, y: s * 0.24))
            cg.addLine(to: CGPoint(x: s * 0.20, y: s * 0.20))
            cg.addLine(to: CGPoint(x: s * 0.24, y: s * 0.36))
            cg.closePath()
            cg.strokePath()
        case "line":
            cg.move(to: CGPoint(x: s * 0.24, y: s * 0.24))
            cg.addLine(to: CGPoint(x: s * 0.76, y: s * 0.76))
            cg.strokePath()
        case "arrow":
            cg.move(to: CGPoint(x: s * 0.24, y: s * 0.24))
            cg.addLine(to: CGPoint(x: s * 0.74, y: s * 0.74))
            cg.strokePath()
            cg.move(to: CGPoint(x: s * 0.42, y: s * 0.74))
            cg.addLine(to: CGPoint(x: s * 0.74, y: s * 0.74))
            cg.addLine(to: CGPoint(x: s * 0.74, y: s * 0.42))
            cg.strokePath()
        case "rect":
            let rp = CGPath(roundedRect: CGRect(x: s * 0.22, y: s * 0.26, width: s * 0.56, height: s * 0.48), cornerWidth: 3, cornerHeight: 3, transform: nil)
            cg.addPath(rp)
            cg.strokePath()
        case "pixelate":
            // Damero de bloques: 3x3, casillas alternas rellenas
            let cell = s * 0.15, gap = s * 0.03, x0 = s * 0.255, y0 = s * 0.255
            for r in 0..<3 {
                for c in 0..<3 {
                    let rc = CGRect(x: x0 + CGFloat(c) * (cell + gap), y: y0 + CGFloat(r) * (cell + gap), width: cell, height: cell)
                    if (r + c) % 2 == 0 {
                        cg.fill(rc)
                    } else {
                        cg.setLineWidth(1.0)
                        cg.stroke(rc.insetBy(dx: 0.5, dy: 0.5))
                    }
                }
            }
        case "redact":
            // Tapado: bloque sólido entre dos líneas de texto
            cg.move(to: CGPoint(x: s * 0.24, y: s * 0.73))
            cg.addLine(to: CGPoint(x: s * 0.60, y: s * 0.73))
            cg.move(to: CGPoint(x: s * 0.24, y: s * 0.27))
            cg.addLine(to: CGPoint(x: s * 0.68, y: s * 0.27))
            cg.strokePath()
            let bar = CGPath(roundedRect: CGRect(x: s * 0.20, y: s * 0.39, width: s * 0.60, height: s * 0.22), cornerWidth: 2, cornerHeight: 2, transform: nil)
            cg.addPath(bar)
            cg.fillPath()
        case "blur":
            cg.addEllipse(in: CGRect(x: s * 0.27, y: s * 0.22, width: s * 0.46, height: s * 0.56))
            cg.strokePath()
            cg.setLineWidth(1.5)
            cg.move(to: CGPoint(x: s * 0.38, y: s * 0.46))
            cg.addLine(to: CGPoint(x: s * 0.62, y: s * 0.46))
            cg.strokePath()
        case "text":
            cg.move(to: CGPoint(x: s * 0.24, y: s * 0.76))
            cg.addLine(to: CGPoint(x: s * 0.76, y: s * 0.76))
            cg.move(to: CGPoint(x: s * 0.50, y: s * 0.76))
            cg.addLine(to: CGPoint(x: s * 0.50, y: s * 0.24))
            cg.move(to: CGPoint(x: s * 0.38, y: s * 0.24))
            cg.addLine(to: CGPoint(x: s * 0.62, y: s * 0.24))
            cg.strokePath()
        case "undo":
            cg.addArc(center: CGPoint(x: s * 0.54, y: s * 0.43), radius: s * 0.20, startAngle: -.pi/2, endAngle: .pi/2, clockwise: false)
            cg.strokePath()
            cg.move(to: CGPoint(x: s * 0.24, y: s * 0.63))
            cg.addLine(to: CGPoint(x: s * 0.54, y: s * 0.63))
            cg.move(to: CGPoint(x: s * 0.24, y: s * 0.63))
            cg.addLine(to: CGPoint(x: s * 0.36, y: s * 0.75))
            cg.move(to: CGPoint(x: s * 0.24, y: s * 0.63))
            cg.addLine(to: CGPoint(x: s * 0.36, y: s * 0.51))
            cg.strokePath()
        case "ocr":
            let m = s * 0.20
            let seg = s * 0.16
            cg.move(to: CGPoint(x: m, y: s - m - seg)); cg.addLine(to: CGPoint(x: m, y: s - m)); cg.addLine(to: CGPoint(x: m + seg, y: s - m))
            cg.move(to: CGPoint(x: s - m - seg, y: s - m)); cg.addLine(to: CGPoint(x: s - m, y: s - m)); cg.addLine(to: CGPoint(x: s - m, y: s - m - seg))
            cg.move(to: CGPoint(x: m, y: m + seg)); cg.addLine(to: CGPoint(x: m, y: m)); cg.addLine(to: CGPoint(x: m + seg, y: m))
            cg.move(to: CGPoint(x: s - m - seg, y: m)); cg.addLine(to: CGPoint(x: s - m, y: m)); cg.addLine(to: CGPoint(x: s - m, y: m + seg))
            cg.move(to: CGPoint(x: s * 0.33, y: s * 0.60)); cg.addLine(to: CGPoint(x: s * 0.67, y: s * 0.60))
            cg.move(to: CGPoint(x: s * 0.33, y: s * 0.48)); cg.addLine(to: CGPoint(x: s * 0.67, y: s * 0.48))
            cg.move(to: CGPoint(x: s * 0.33, y: s * 0.36)); cg.addLine(to: CGPoint(x: s * 0.54, y: s * 0.36))
            cg.strokePath()
        case "copy":
            let p1 = CGPath(roundedRect: CGRect(x: s * 0.34, y: s * 0.22, width: s * 0.44, height: s * 0.44), cornerWidth: 2.5, cornerHeight: 2.5, transform: nil)
            cg.addPath(p1)
            cg.strokePath()
            cg.move(to: CGPoint(x: s * 0.22, y: s * 0.38))
            cg.addLine(to: CGPoint(x: s * 0.22, y: s * 0.78))
            cg.addLine(to: CGPoint(x: s * 0.62, y: s * 0.78))
            cg.strokePath()
        case "save":
            cg.move(to: CGPoint(x: s * 0.50, y: s * 0.80)); cg.addLine(to: CGPoint(x: s * 0.50, y: s * 0.38))
            cg.move(to: CGPoint(x: s * 0.35, y: s * 0.53)); cg.addLine(to: CGPoint(x: s * 0.50, y: s * 0.38)); cg.addLine(to: CGPoint(x: s * 0.65, y: s * 0.53))
            cg.move(to: CGPoint(x: s * 0.22, y: s * 0.30)); cg.addLine(to: CGPoint(x: s * 0.22, y: s * 0.22)); cg.addLine(to: CGPoint(x: s * 0.78, y: s * 0.22)); cg.addLine(to: CGPoint(x: s * 0.78, y: s * 0.30))
            cg.strokePath()
        case "close":
            cg.move(to: CGPoint(x: s * 0.28, y: s * 0.28)); cg.addLine(to: CGPoint(x: s * 0.72, y: s * 0.72))
            cg.move(to: CGPoint(x: s * 0.72, y: s * 0.28)); cg.addLine(to: CGPoint(x: s * 0.28, y: s * 0.72))
            cg.strokePath()
        default:
            break
        }
        cg.restoreGState()
    }
}

final class CaptureOverlayWindow: NSWindow {
    override var canBecomeKey: Bool { return true }
    override var canBecomeMain: Bool { return true }
}

private final class OverlayCanvasView: NSView, NSTextFieldDelegate {
    override var isFlipped: Bool { return true }
    override var acceptsFirstResponder: Bool { return true }

    var config: AppConfig
    var desktopCG: CGImage?
    var desktopNS: NSImage?
    var unionBounds: CGRect = .zero

    var selection: CGRect = .zero
    var hasSelection: Bool = false
    var autoTranscribe: Bool = false
    var ocrSubRegionMode: Bool = false
    var ocrSubRect: CGRect = .zero

    var dragMode: String?
    var dragOrigin: CGPoint = .zero
    var origSelection: CGRect = .zero
    var origAnnSnap: AnnotationItem?

    var annotations: [AnnotationItem] = []
    var redoStack: [AnnotationItem] = []
    var activeAnnotation: AnnotationItem?
    var selectedAnnotation: AnnotationItem?
    var editingTextAnnotation: AnnotationItem?

    var currentTool: ToolKind = .arrow
    var currentColor: String
    var currentSize: Int
    var strokeWidthPx: CGFloat = 5
    var blurRadiusPx: CGFloat = 18
    var currentBlurMode: BlurKind
    var showWidthPreview: Bool = false
    var lastMousePos: CGPoint = .zero
    var widthPreviewTimer: Timer?

    private var blurredPreviewCG: CGImage?
    private var blurredPreviewKey: String?

    private let toolsBar = LiquidGlassBarView(frame: .zero)
    private let actionsBar = LiquidGlassBarView(frame: .zero)
    private let stylePopover = LiquidGlassBarView(frame: .zero)
    private var toolButtons: [ToolKind: ToolGlyphButton] = [:]
    /// Un icono por modo de privacidad; los tres activan la herramienta .blur
    private var blurButtons: [BlurKind: ToolGlyphButton] = [:]
    private let colorSwatchBtn = NSButton(frame: NSRect(x: 10, y: 0, width: 24, height: 24))
    private var undoBtn: ToolGlyphButton!
    private var ocrBtn: ToolGlyphButton!
    private var copyBtn: ToolGlyphButton!
    private var saveBtn: ToolGlyphButton!
    private var closeBtn: ToolGlyphButton!
    private var gaussBtn: NSButton!
    private var pixelBtn: NSButton!
    private var redactBtn: NSButton!
    private let textInput = NSTextField(frame: NSRect(x: 0, y: 0, width: 220, height: 28))

    var onFinishedCopy: ((String) -> Void)?
    var onFinishedSave: ((String) -> Void)?
    var onTranscribeRequested: ((CGImage) -> Void)?
    var onCancelled: (() -> Void)?

    init(config: AppConfig) {
        self.config = config
        self.currentColor = config.defaultColor
        self.currentSize = config.defaultStrokeSize
        self.strokeWidthPx = Renderer.strengthToStroke(config.defaultStrokeSize)
        self.blurRadiusPx = config.defaultBlurStrength == 1 ? 10 : (config.defaultBlurStrength == 3 ? 28 : 18)
        self.currentBlurMode = config.resolvedBlurMode()
        super.init(frame: .zero)

        buildBars()
        textInput.isHidden = true
        textInput.font = NSFont.boldSystemFont(ofSize: 13)
        textInput.backgroundColor = NSColor(srgbRed: 15/255, green: 23/255, blue: 42/255, alpha: 0.96)
        textInput.textColor = .white
        textInput.delegate = self
        addSubview(textInput)
    }
    required init?(coder: NSCoder) { fatalError() }

    private func buildBars() {
        let orange = NSColor(srgbRed: 217/255, green: 72/255, blue: 6/255, alpha: 1)
        let darkInk = NSColor(srgbRed: 24/255, green: 24/255, blue: 27/255, alpha: 1)

        // Vertical tools bar
        let specs: [(ToolKind, String, String)] = [
            (.select, "select", I18n.t("tip_select")),
            (.freehand, "freehand", I18n.t("tip_freehand")),
            (.line, "line", I18n.t("tip_line")),
            (.arrow, "arrow", I18n.t("tip_arrow")),
            (.rect, "rect", I18n.t("tip_rect")),
            (.blur, "blur", I18n.t("tip_blur")),
            (.text, "text", I18n.t("tip_text"))
        ]
        var y: CGFloat = 6
        for (tk, icon, tip) in specs {
            if tk == .blur {
                let modes: [(BlurKind, String, String)] = [
                    (.pixelate, "pixelate", I18n.t("tip_blur_pixel")),
                    (.redact, "redact", I18n.t("tip_blur_redact")),
                    (.gaussian, "blur", I18n.t("tip_blur_gauss"))
                ]
                for (mode, mIcon, mTip) in modes {
                    let bb = ToolGlyphButton(frame: NSRect(x: 5, y: y, width: 34, height: 34))
                    bb.toolKind = .blur
                    bb.blurMode = mode
                    bb.iconName = mIcon
                    bb.iconTint = darkInk
                    bb.toolTip = mTip
                    bb.target = self
                    bb.action = #selector(blurModeToolClicked(_:))
                    bb.onRightClick = { [weak self] in
                        guard let self = self else { return }
                        self.setTool(.blur)
                        self.toggleBlurMode()
                    }
                    blurButtons[mode] = bb
                    toolsBar.addSubview(bb)
                    y += 37
                }
                _ = icon; _ = tip
                continue
            }
            let b = ToolGlyphButton(frame: NSRect(x: 5, y: y, width: 34, height: 34))
            b.toolKind = tk
            b.iconName = icon
            b.iconTint = darkInk
            b.toolTip = tip
            b.target = self
            b.action = #selector(toolClicked(_:))
            toolButtons[tk] = b
            toolsBar.addSubview(b)
            y += 37
        }

        let sep = NSBox(frame: NSRect(x: 10, y: y + 2, width: 24, height: 1))
        sep.boxType = .separator
        toolsBar.addSubview(sep)
        y += 8

        colorSwatchBtn.frame = NSRect(x: 10, y: y, width: 24, height: 24)
        colorSwatchBtn.isBordered = false
        colorSwatchBtn.title = ""
        colorSwatchBtn.wantsLayer = true
        colorSwatchBtn.layer?.cornerRadius = 6
        colorSwatchBtn.layer?.borderWidth = 1.5
        colorSwatchBtn.layer?.borderColor = NSColor(white: 0.1, alpha: 0.55).cgColor
        colorSwatchBtn.target = self
        colorSwatchBtn.action = #selector(toggleStylePopover)
        colorSwatchBtn.toolTip = I18n.t("tip_color")
        toolsBar.addSubview(colorSwatchBtn)
        y += 29

        undoBtn = ToolGlyphButton(frame: NSRect(x: 5, y: y, width: 34, height: 34))
        undoBtn.iconName = "undo"
        undoBtn.iconTint = darkInk
        undoBtn.toolTip = I18n.t("tip_undo")
        undoBtn.target = self
        undoBtn.action = #selector(undoClicked)
        toolsBar.addSubview(undoBtn)
        y += 40

        toolsBar.frame = NSRect(x: 0, y: 0, width: 44, height: y)
        toolsBar.isHidden = true
        addSubview(toolsBar)

        // Horizontal actions bar — all 3 primary action icons unified in CaptureUltra orange!
        var ax: CGFloat = 6
        ocrBtn = ToolGlyphButton(frame: NSRect(x: ax, y: 5, width: 34, height: 34))
        ocrBtn.iconName = "ocr"
        ocrBtn.iconTint = orange
        ocrBtn.toolTip = I18n.t("tip_ocr")
        ocrBtn.target = self
        ocrBtn.action = #selector(ocrClicked)
        ocrBtn.onRightClick = { [weak self] in self?.enterOcrSubRegionMode() }
        actionsBar.addSubview(ocrBtn)
        ax += 37

        copyBtn = ToolGlyphButton(frame: NSRect(x: ax, y: 5, width: 34, height: 34))
        copyBtn.iconName = "copy"
        copyBtn.iconTint = orange
        copyBtn.toolTip = I18n.t("tip_copy")
        copyBtn.target = self
        copyBtn.action = #selector(copyClicked)
        actionsBar.addSubview(copyBtn)
        ax += 37

        saveBtn = ToolGlyphButton(frame: NSRect(x: ax, y: 5, width: 34, height: 34))
        saveBtn.iconName = "save"
        saveBtn.iconTint = orange
        saveBtn.toolTip = I18n.t("tip_save")
        saveBtn.target = self
        saveBtn.action = #selector(saveClicked)
        actionsBar.addSubview(saveBtn)
        ax += 36

        let vsep = NSBox(frame: NSRect(x: ax + 2, y: 10, width: 1, height: 24))
        vsep.boxType = .separator
        actionsBar.addSubview(vsep)
        ax += 8

        closeBtn = ToolGlyphButton(frame: NSRect(x: ax, y: 5, width: 34, height: 34))
        closeBtn.iconName = "close"
        closeBtn.iconTint = NSColor(srgbRed: 220/255, green: 38/255, blue: 38/255, alpha: 1)
        closeBtn.hoverTint = NSColor(srgbRed: 220/255, green: 38/255, blue: 38/255, alpha: 1)
        closeBtn.toolTip = I18n.t("tip_close")
        closeBtn.target = self
        closeBtn.action = #selector(closeClicked)
        actionsBar.addSubview(closeBtn)
        ax += 40

        actionsBar.frame = NSRect(x: 0, y: 0, width: ax, height: 44)
        actionsBar.isHidden = true
        addSubview(actionsBar)

        // Style popover
        let palette = ["#F25C05", "#EF4444", "#F59E0B", "#10B981", "#2563EB", "#18181B"]
        var px: CGFloat = 10
        for hex in palette {
            let cb = NSButton(frame: NSRect(x: px, y: 10, width: 20, height: 20))
            cb.isBordered = false
            cb.title = hex
            cb.font = NSFont.systemFont(ofSize: 0.1)
            cb.wantsLayer = true
            cb.layer?.backgroundColor = Renderer.parseColor(hex).cgColor
            cb.layer?.cornerRadius = 5
            cb.target = self
            cb.action = #selector(paletteColorClicked(_:))
            stylePopover.addSubview(cb)
            px += 25
        }
        gaussBtn = NSButton(title: "Gauss", target: self, action: #selector(gaussClicked))
        gaussBtn.frame = NSRect(x: 8, y: 38, width: 48, height: 24)
        pixelBtn = NSButton(title: "Pixel", target: self, action: #selector(pixelClicked))
        pixelBtn.frame = NSRect(x: 58, y: 38, width: 48, height: 24)
        redactBtn = NSButton(title: "Redact", target: self, action: #selector(redactClicked))
        redactBtn.frame = NSRect(x: 108, y: 38, width: 50, height: 24)
        redactBtn.toolTip = I18n.t("blur_redact")
        for b in [gaussBtn!, pixelBtn!, redactBtn!] {
            b.setButtonType(.pushOnPushOff)
            b.font = NSFont.systemFont(ofSize: 11, weight: .semibold)
            stylePopover.addSubview(b)
        }
        updateBlurModeButtons()
        stylePopover.frame = NSRect(x: 0, y: 0, width: 165, height: 72)
        stylePopover.isHidden = true
        addSubview(stylePopover)

        updateColorUI()
        setTool(.arrow)
    }

    fileprivate func verifyToolbarLayout() throws {
        func check(_ cond: Bool, _ msg: String) throws {
            if !cond {
                throw NSError(domain: "ToolbarLayout", code: 1, userInfo: [NSLocalizedDescriptionKey: "ASSERT FAILED: \(msg)"])
            }
        }
        try check(toolsBar.isFlipped && actionsBar.isFlipped && stylePopover.isFlipped, "LiquidGlassBarView must be top-down flipped")
        try check(toolsBar.material == .popover && actionsBar.material == .popover, "LiquidGlassBarView material must be .popover")
        try check(toolsBar.appearance?.name == .aqua && actionsBar.appearance?.name == .aqua, "LiquidGlassBarView appearance must be .aqua")
        guard let selectBtn = toolButtons[.select],
              let freehandBtn = toolButtons[.freehand],
              let textBtn = toolButtons[.text] else {
            try check(false, "Missing expected tool buttons")
            return
        }
        try check(selectBtn.frame.minY < freehandBtn.frame.minY, "Select must appear above Freehand")
        try check(textBtn.frame.minY < undoBtn.frame.minY, "Text must appear above Undo")

        func measureTopBottomInk(_ btn: ToolGlyphButton) -> (top: Int, bottom: Int) {
            let w = 34, h = 34
            guard let cs = CGColorSpace(name: CGColorSpace.sRGB),
                  let cg = CGContext(
                      data: nil,
                      width: w,
                      height: h,
                      bitsPerComponent: 8,
                      bytesPerRow: w * 4,
                      space: cs,
                      bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
                  ) else { return (0, 0) }
            cg.clear(CGRect(x: 0, y: 0, width: w, height: h))
            cg.saveGState()
            cg.translateBy(x: 0, y: CGFloat(h))
            cg.scaleBy(x: 1, y: -1)
            NSGraphicsContext.saveGraphicsState()
            NSGraphicsContext.current = NSGraphicsContext(cgContext: cg, flipped: btn.isFlipped)
            btn.draw(btn.bounds)
            NSGraphicsContext.restoreGraphicsState()
            cg.restoreGState()
            guard let raw = cg.data else { return (0, 0) }
            let bytes = raw.assumingMemoryBound(to: UInt8.self)
            var topInk = 0
            var bottomInk = 0
            for y in 0..<h {
                for x in 0..<w {
                    let alpha = bytes[y * (w * 4) + x * 4 + 3]
                    if alpha > 40 {
                        if y < 12 { topInk += 1 }
                        else if y >= 22 { bottomInk += 1 }
                    }
                }
            }
            return (topInk, bottomInk)
        }

        let tInk = measureTopBottomInk(textBtn)
        try check(tInk.top > tInk.bottom, "Text 'T' icon must draw upright (top=\(tInk.top), bottom=\(tInk.bottom))")
        let sInk = measureTopBottomInk(saveBtn)
        try check(sInk.bottom > sInk.top, "Save tray icon must have tray at bottom (top=\(sInk.top), bottom=\(sInk.bottom))")
    }

    func start(shot: CGImage, union: CGRect, autoTranscribe: Bool) {
        self.desktopCG = shot
        self.desktopNS = NSImage(cgImage: shot, size: union.size)
        self.unionBounds = union
        self.autoTranscribe = autoTranscribe
        self.ocrSubRegionMode = false
        self.ocrSubRect = .zero
        self.hasSelection = false
        self.selection = .zero
        self.dragMode = nil
        self.annotations.removeAll()
        self.redoStack.removeAll()
        self.activeAnnotation = nil
        self.selectedAnnotation = nil
        self.origAnnSnap = nil
        self.editingTextAnnotation = nil
        invalidateBlurPreview()
        textInput.isHidden = true
        hideBars()
        undoBtn.isEnabled = false
        setTool(.arrow)
        needsDisplay = true
    }

    @objc private func toolClicked(_ sender: ToolGlyphButton) {
        if let tk = sender.toolKind { setTool(tk) }
    }
    @objc private func blurModeToolClicked(_ sender: ToolGlyphButton) {
        if let mode = sender.blurMode { setBlurMode(mode) }
        setTool(.blur)
    }
    @objc private func undoClicked() { undo() }
    @objc private func ocrClicked() { transcribeAndClose() }
    @objc private func copyClicked() { copyAndClose() }
    @objc private func saveClicked() { saveAndClose() }
    @objc private func closeClicked() { cancelCapture() }
    @objc private func gaussClicked() { setBlurMode(.gaussian) }
    @objc private func pixelClicked() { setBlurMode(.pixelate) }
    @objc private func redactClicked() { setBlurMode(.redact) }

    private func updateBlurModeButtons() {
        gaussBtn?.state = currentBlurMode == .gaussian ? .on : .off
        pixelBtn?.state = currentBlurMode == .pixelate ? .on : .off
        redactBtn?.state = currentBlurMode == .redact ? .on : .off
        for (mode, btn) in blurButtons {
            btn.isSelectedTool = (currentTool == .blur && mode == currentBlurMode)
        }
    }
    @objc private func paletteColorClicked(_ sender: NSButton) {
        currentColor = sender.title
        config.defaultColor = currentColor
        updateColorUI()
        if let sel = selectedAnnotation, sel.kind != .blur {
            sel.colorHex = currentColor
            needsDisplay = true
        }
        stylePopover.isHidden = true
    }

    @objc private func toggleStylePopover() {
        if !stylePopover.isHidden {
            stylePopover.isHidden = true
            return
        }
        var px = toolsBar.frame.maxX + 6
        if px + stylePopover.frame.width > bounds.width - 6 {
            px = toolsBar.frame.minX - stylePopover.frame.width - 6
        }
        let py = max(6, min(toolsBar.frame.minY + colorSwatchBtn.frame.minY - 20, bounds.height - stylePopover.frame.height - 6))
        stylePopover.frame.origin = CGPoint(x: px, y: py)
        stylePopover.isHidden = false
    }

    private func updateColorUI() {
        colorSwatchBtn.layer?.backgroundColor = Renderer.parseColor(currentColor).cgColor
    }

    func refreshLocale() {
        toolButtons[.select]?.toolTip = I18n.t("tip_select")
        toolButtons[.freehand]?.toolTip = I18n.t("tip_freehand")
        toolButtons[.line]?.toolTip = I18n.t("tip_line")
        toolButtons[.arrow]?.toolTip = I18n.t("tip_arrow")
        toolButtons[.rect]?.toolTip = I18n.t("tip_rect")
        blurButtons[.pixelate]?.toolTip = I18n.t("tip_blur_pixel")
        blurButtons[.redact]?.toolTip = I18n.t("tip_blur_redact")
        blurButtons[.gaussian]?.toolTip = I18n.t("tip_blur_gauss")
        toolButtons[.text]?.toolTip = I18n.t("tip_text")
        colorSwatchBtn.toolTip = I18n.t("tip_color")
        undoBtn?.toolTip = I18n.t("tip_undo")
        ocrBtn?.toolTip = I18n.t("tip_ocr")
        copyBtn?.toolTip = I18n.t("tip_copy")
        saveBtn?.toolTip = I18n.t("tip_save")
        closeBtn?.toolTip = I18n.t("tip_close")
    }

    private func setTool(_ tk: ToolKind) {
        if !textInput.isHidden { commitTextInput() }
        currentTool = tk
        for (k, btn) in toolButtons {
            btn.isSelectedTool = (k == tk)
        }
        updateBlurModeButtons()
    }

    private func setBlurMode(_ mode: BlurKind) {
        currentBlurMode = mode
        config.defaultBlurMode = AppConfig.blurModeString(mode)
        config.blurModeUserSet = true
        updateBlurModeButtons()
        stylePopover.isHidden = true
    }

    private func toggleBlurMode() {
        // Clic derecho: Gauss -> Pixel -> Redact -> Gauss
        switch currentBlurMode {
        case .gaussian: setBlurMode(.pixelate)
        case .pixelate: setBlurMode(.redact)
        case .redact: setBlurMode(.gaussian)
        }
    }

    private func enterOcrSubRegionMode() {
        if !textInput.isHidden { commitTextInput() }
        stylePopover.isHidden = true
        ocrSubRegionMode = true
        ocrSubRect = .zero
        selectedAnnotation = nil
        dragMode = nil
        hideBars()
        NSCursor.crosshair.set()
        needsDisplay = true
    }

    private func hideBars() {
        toolsBar.isHidden = true
        actionsBar.isHidden = true
        stylePopover.isHidden = true
    }

    private func positionBars() {
        guard hasSelection, selection.width >= 8, selection.height >= 8 else {
            hideBars()
            return
        }
        stylePopover.isHidden = true
        let gap: CGFloat = 6
        let aw = actionsBar.frame.width
        let ah = actionsBar.frame.height
        let tw = toolsBar.frame.width
        let th = toolsBar.frame.height

        let ax = max(6, min(selection.maxX - aw, bounds.width - aw - 6))
        let ay: CGFloat
        if selection.maxY + gap + ah <= bounds.height - 6 {
            ay = selection.maxY + gap
        } else if selection.minY - gap - ah >= 6 {
            ay = selection.minY - gap - ah
        } else {
            ay = max(6, selection.maxY - ah - 6)
        }

        let tx: CGFloat
        if selection.maxX + gap + tw <= bounds.width - 6 {
            tx = selection.maxX + gap
        } else if selection.minX - gap - tw >= 6 {
            tx = selection.minX - gap - tw
        } else {
            tx = max(6, selection.maxX - gap - tw)
        }
        var ty = max(6, min(selection.maxY - th, bounds.height - th - 6))
        if NSRect(x: tx, y: ty, width: tw, height: th).intersects(NSRect(x: ax, y: ay, width: aw, height: ah)) {
            ty = max(6, ay - th - gap)
        }
        toolsBar.frame.origin = CGPoint(x: tx, y: ty)
        actionsBar.frame.origin = CGPoint(x: ax, y: ay)
        toolsBar.isHidden = false
        actionsBar.isHidden = false
    }

    private func scaleFactorX() -> CGFloat {
        guard let cg = desktopCG, unionBounds.width > 0 else { return 1 }
        return CGFloat(cg.width) / unionBounds.width
    }
    private func scaleFactorY() -> CGFloat {
        guard let cg = desktopCG, unionBounds.height > 0 else { return 1 }
        return CGFloat(cg.height) / unionBounds.height
    }

    private func toImageRect(_ r: CGRect) -> CGRect {
        let sx = scaleFactorX()
        let sy = scaleFactorY()
        return CGRect(x: r.origin.x * sx, y: r.origin.y * sy, width: r.width * sx, height: r.height * sy)
    }

    private func toImageAnnotations() -> [AnnotationItem] {
        let sx = scaleFactorX()
        let sy = scaleFactorY()
        let s = (sx + sy) / 2.0
        return annotations.map { src in
            let dst = AnnotationItem(kind: src.kind)
            dst.blurMode = src.blurMode
            dst.redactColorHex = src.redactColorHex
            dst.strength = src.strength
            dst.strokeWidthPx = src.strokeWidthPx * s
            dst.blurRadiusPx = src.blurRadiusPx * s
            dst.colorHex = src.colorHex
            dst.bounds = toImageRect(src.bounds)
            dst.startPoint = CGPoint(x: src.startPoint.x * sx, y: src.startPoint.y * sy)
            dst.endPoint = CGPoint(x: src.endPoint.x * sx, y: src.endPoint.y * sy)
            dst.points = src.points.map { CGPoint(x: $0.x * sx, y: $0.y * sy) }
            dst.textValue = src.textValue
            return dst
        }
    }

    private func invalidateBlurPreview() {
        blurredPreviewCG = nil
        blurredPreviewKey = nil
    }

    private func getBlurredCropCG() -> CGImage? {
        guard let cg = desktopCG, hasSelection, selection.width >= 2, selection.height >= 2 else { return nil }
        var blurs: [AnnotationItem] = annotations.filter { $0.kind == .blur }
        if let act = activeAnnotation, act.kind == .blur, act.bounds.width >= 2, act.bounds.height >= 2 {
            blurs.append(act)
        }
        if blurs.isEmpty { return nil }
        let key = "\(selection)|" + blurs.map { "\($0.bounds)-\($0.blurMode.rawValue)-\($0.blurRadiusPx)-\($0.redactColorHex)" }.joined(separator: "|")
        if key == blurredPreviewKey, let cached = blurredPreviewCG { return cached }
        let sx = scaleFactorX()
        let sy = scaleFactorY()
        let s = (sx + sy) / 2.0
        let imgBlurs: [AnnotationItem] = blurs.map { b in
            let nb = AnnotationItem(kind: .blur)
            nb.blurMode = b.blurMode
            nb.redactColorHex = b.redactColorHex
            nb.strength = b.strength
            nb.blurRadiusPx = b.blurRadiusPx * s
            nb.bounds = toImageRect(b.bounds)
            return nb
        }
        blurredPreviewCG = Renderer.applyBlursToCrop(baseImage: cg, crop: toImageRect(selection), annotations: imgBlurs)
        blurredPreviewKey = key
        return blurredPreviewCG
    }

    override func draw(_ dirtyRect: NSRect) {
        guard let nsImg = desktopNS, let cg = NSGraphicsContext.current?.cgContext else { return }
        nsImg.draw(in: bounds, from: .zero, operation: .sourceOver, fraction: 1.0, respectFlipped: true, hints: nil)

        NSColor(white: 0, alpha: 0.48).setFill()
        if !hasSelection || selection.width < 2 || selection.height < 2 {
            bounds.fill()
            drawBanner(autoTranscribe
                ? I18n.t("banner_ocr_start")
                : I18n.t("banner_drag_hint"),
                highlightOcr: autoTranscribe)
            return
        }

        NSRect(x: 0, y: 0, width: bounds.width, height: selection.minY).fill()
        NSRect(x: 0, y: selection.maxY, width: bounds.width, height: bounds.height - selection.maxY).fill()
        NSRect(x: 0, y: selection.minY, width: selection.minX, height: selection.height).fill()
        NSRect(x: selection.maxX, y: selection.minY, width: bounds.width - selection.maxX, height: selection.height).fill()

        if let blurred = getBlurredCropCG() {
            let bImg = NSImage(cgImage: blurred, size: selection.size)
            bImg.draw(in: selection, from: .zero, operation: .sourceOver, fraction: 1.0, respectFlipped: true, hints: nil)
        }

        cg.saveGState()
        cg.clip(to: selection)
        for ann in annotations {
            Renderer.drawVectorAnnotation(cg: cg, ann: ann, offsetX: 0, offsetY: 0, flippedCoords: true)
        }
        if let act = activeAnnotation {
            if act.kind == .blur {
                let p = NSBezierPath(rect: act.bounds)
                p.setLineDash([4, 3], count: 2, phase: 0)
                NSColor(srgbRed: 56/255, green: 189/255, blue: 248/255, alpha: 1).setStroke()
                p.lineWidth = 1.5
                p.stroke()
            } else {
                Renderer.drawVectorAnnotation(cg: cg, ann: act, offsetX: 0, offsetY: 0, flippedCoords: true)
            }
        }
        cg.restoreGState()

        NSColor(white: 0, alpha: 0.7).setStroke()
        NSBezierPath(rect: selection).stroke()
        let dash = NSBezierPath(rect: selection)
        dash.setLineDash([4, 4], count: 2, phase: 0)
        NSColor(white: 1, alpha: 0.92).setStroke()
        dash.stroke()

        for hr in selectionHandleRects().values {
            NSColor.white.setFill()
            hr.fill()
            NSColor(srgbRed: 234/255, green: 88/255, blue: 12/255, alpha: 1).setStroke()
            NSBezierPath(rect: hr).stroke()
        }

        if let selAnn = selectedAnnotation, annotations.contains(where: { $0 === selAnn }) {
            for hr in annotationHandles(selAnn).values {
                let path = (selAnn.kind == .arrow || selAnn.kind == .line)
                    ? NSBezierPath(ovalIn: hr)
                    : NSBezierPath(rect: hr)
                NSColor.white.setFill()
                path.fill()
                NSColor(srgbRed: 234/255, green: 88/255, blue: 12/255, alpha: 1).setStroke()
                path.lineWidth = 1.5
                path.stroke()
            }
        }

        // Dimensions badge
        let dimStr = "\(Int(selection.width))×\(Int(selection.height))" as NSString
        let dimAttrs: [NSAttributedString.Key: Any] = [
            .font: NSFont.boldSystemFont(ofSize: 11),
            .foregroundColor: NSColor.white
        ]
        let sz = dimStr.size(withAttributes: dimAttrs)
        let by = selection.minY - (sz.height + 6) >= 4 ? selection.minY - (sz.height + 6) : selection.minY + 4
        let badge = NSRect(x: selection.minX, y: by, width: sz.width + 12, height: sz.height + 4)
        NSColor(white: 0.08, alpha: 0.86).setFill()
        NSBezierPath(roundedRect: badge, xRadius: 4, yRadius: 4).fill()
        dimStr.draw(at: NSPoint(x: badge.minX + 6, y: badge.minY + 2), withAttributes: dimAttrs)

        if ocrSubRegionMode {
            if ocrSubRect.width >= 2 && ocrSubRect.height >= 2 {
                NSColor(srgbRed: 242/255, green: 92/255, blue: 5/255, alpha: 0.14).setFill()
                ocrSubRect.fill()
                let op = NSBezierPath(rect: ocrSubRect)
                op.lineWidth = 2
                op.setLineDash([5, 4], count: 2, phase: 0)
                NSColor(srgbRed: 242/255, green: 92/255, blue: 5/255, alpha: 1).setStroke()
                op.stroke()
            }
            drawBanner(I18n.t("banner_ocr_sub"), highlightOcr: true)
        }

        if showWidthPreview {
            let isBlur = (currentTool == .blur)
            let dia = isBlur ? blurRadiusPx : strokeWidthPx
            let cr = NSRect(x: lastMousePos.x - dia / 2, y: lastMousePos.y - dia / 2, width: dia, height: dia)
            let fillCol = isBlur ? NSColor(srgbRed: 1, green: 237/255, blue: 213/255, alpha: 0.6) : Renderer.parseColor(currentColor)
            fillCol.setFill()
            NSBezierPath(ovalIn: cr).fill()
            NSColor.white.setStroke()
            NSBezierPath(ovalIn: cr.insetBy(dx: -0.5, dy: -0.5)).stroke()
        }
    }

    private func drawBanner(_ msg: String, highlightOcr: Bool) {
        let attrs: [NSAttributedString.Key: Any] = [
            .font: NSFont.boldSystemFont(ofSize: 13),
            .foregroundColor: NSColor.white
        ]
        let sz = (msg as NSString).size(withAttributes: attrs)
        let box = NSRect(x: (bounds.width - (sz.width + 28)) / 2, y: 22, width: sz.width + 28, height: sz.height + 14)
        let bg = highlightOcr
            ? NSColor(srgbRed: 154/255, green: 52/255, blue: 18/255, alpha: 0.94)
            : NSColor(srgbRed: 24/255, green: 24/255, blue: 27/255, alpha: 0.9)
        bg.setFill()
        NSBezierPath(roundedRect: box, xRadius: 8, yRadius: 8).fill()
        (msg as NSString).draw(at: NSPoint(x: box.minX + 14, y: box.minY + 7), withAttributes: attrs)
    }

    private func selectionHandleRects() -> [String: CGRect] {
        guard hasSelection else { return [:] }
        let hs: CGFloat = 7
        let h = hs / 2
        let cx = selection.midX
        let cy = selection.midY
        return [
            "tl": CGRect(x: selection.minX - h, y: selection.minY - h, width: hs, height: hs),
            "t":  CGRect(x: cx - h, y: selection.minY - h, width: hs, height: hs),
            "tr": CGRect(x: selection.maxX - h, y: selection.minY - h, width: hs, height: hs),
            "r":  CGRect(x: selection.maxX - h, y: cy - h, width: hs, height: hs),
            "br": CGRect(x: selection.maxX - h, y: selection.maxY - h, width: hs, height: hs),
            "b":  CGRect(x: cx - h, y: selection.maxY - h, width: hs, height: hs),
            "bl": CGRect(x: selection.minX - h, y: selection.maxY - h, width: hs, height: hs),
            "l":  CGRect(x: selection.minX - h, y: cy - h, width: hs, height: hs)
        ]
    }

    private func annotationHandles(_ ann: AnnotationItem) -> [String: CGRect] {
        if ann.kind == .rect || ann.kind == .blur {
            let hs: CGFloat = 8
            let h = hs / 2
            let r = ann.bounds
            return [
                "tl": CGRect(x: r.minX - h, y: r.minY - h, width: hs, height: hs),
                "tr": CGRect(x: r.maxX - h, y: r.minY - h, width: hs, height: hs),
                "bl": CGRect(x: r.minX - h, y: r.maxY - h, width: hs, height: hs),
                "br": CGRect(x: r.maxX - h, y: r.maxY - h, width: hs, height: hs)
            ]
        } else if ann.kind == .arrow || ann.kind == .line {
            let ps: CGFloat = 9
            let h = ps / 2
            return [
                "start": CGRect(x: ann.startPoint.x - h, y: ann.startPoint.y - h, width: ps, height: ps),
                "end":   CGRect(x: ann.endPoint.x - h, y: ann.endPoint.y - h, width: ps, height: ps)
            ]
        }
        return [:]
    }

    private static func distPointToSegment(_ p: CGPoint, _ a: CGPoint, _ b: CGPoint) -> CGFloat {
        let dx = b.x - a.x
        let dy = b.y - a.y
        let lenSq = dx * dx + dy * dy
        if lenSq < 1 { return hypot(p.x - a.x, p.y - a.y) }
        let t = max(0, min(1, ((p.x - a.x) * dx + (p.y - a.y) * dy) / lenSq))
        return hypot(p.x - (a.x + t * dx), p.y - (a.y + t * dy))
    }

    private func hitTestTopAnnotation(_ p: CGPoint) -> AnnotationItem? {
        for ann in annotations.reversed() {
            let tol = max(10, ann.strokeWidthPx / 2 + 6)
            switch ann.kind {
            case .blur:
                if ann.bounds.insetBy(dx: -4, dy: -4).contains(p) { return ann }
            case .rect:
                let outer = ann.bounds.insetBy(dx: -tol, dy: -tol)
                if !outer.contains(p) { break }
                if currentTool == .select { return ann }
                let inner = ann.bounds.insetBy(dx: tol, dy: tol)
                if inner.width > 4 && inner.height > 4 && inner.contains(p) { break }
                return ann
            case .arrow, .line:
                if OverlayCanvasView.distPointToSegment(p, ann.startPoint, ann.endPoint) <= tol { return ann }
            case .freehand:
                for i in 1..<ann.points.count {
                    if OverlayCanvasView.distPointToSegment(p, ann.points[i - 1], ann.points[i]) <= tol { return ann }
                }
            case .text:
                if ann.visualBounds().insetBy(dx: -6, dy: -6).contains(p) { return ann }
            case .select:
                break
            }
        }
        return nil
    }

    private func clampToSelection(_ p: CGPoint) -> CGPoint {
        guard hasSelection else { return p }
        return CGPoint(x: max(selection.minX, min(p.x, selection.maxX)), y: max(selection.minY, min(p.y, selection.maxY)))
    }

    private static func snap45(_ origin: CGPoint, _ target: CGPoint) -> CGPoint {
        let dx = target.x - origin.x
        let dy = target.y - origin.y
        let len = hypot(dx, dy)
        if len < 2 { return target }
        let snapped = round(atan2(dy, dx) / (.pi / 4)) * (.pi / 4)
        return CGPoint(x: origin.x + cos(snapped) * len, y: origin.y + sin(snapped) * len)
    }

    override func rightMouseDown(with event: NSEvent) {
        if ocrSubRegionMode {
            ocrSubRegionMode = false
            ocrSubRect = .zero
            dragMode = nil
            positionBars()
            needsDisplay = true
            return
        }
        if hasSelection {
            hasSelection = false
            selection = .zero
            annotations.removeAll()
            redoStack.removeAll()
            activeAnnotation = nil
            selectedAnnotation = nil
            invalidateBlurPreview()
            hideBars()
            textInput.isHidden = true
            needsDisplay = true
        } else {
            cancelCapture()
        }
    }

    override func mouseDown(with event: NSEvent) {
        if !textInput.isHidden { commitTextInput() }
        if !stylePopover.isHidden { stylePopover.isHidden = true }
        let p = convert(event.locationInWindow, from: nil)

        if ocrSubRegionMode {
            dragMode = "ocr_sub"
            dragOrigin = p
            ocrSubRect = CGRect(origin: p, size: .zero)
            needsDisplay = true
            return
        }

        if event.clickCount == 2 {
            if hasSelection, let hit = hitTestTopAnnotation(p), hit.kind == .text {
                selectedAnnotation = hit
                editingTextAnnotation = hit
                textInput.stringValue = hit.textValue
                textInput.frame.origin = CGPoint(x: max(4, min(hit.startPoint.x, bounds.width - textInput.frame.width - 4)),
                                                 y: max(4, min(hit.startPoint.y - 22, bounds.height - textInput.frame.height - 4)))
                textInput.isHidden = false
                window?.makeFirstResponder(textInput)
                return
            }
            if !autoTranscribe {
                hasSelection = true
                selection = bounds
                positionBars()
                needsDisplay = true
            }
            return
        }

        if !hasSelection {
            dragMode = "select"
            dragOrigin = p
            selection = CGRect(origin: p, size: .zero)
            hasSelection = true
            selectedAnnotation = nil
            hideBars()
            needsDisplay = true
            return
        }

        if let sel = selectedAnnotation {
            for (k, hr) in annotationHandles(sel) where hr.insetBy(dx: -5, dy: -5).contains(p) {
                dragMode = "ann_handle:" + k
                dragOrigin = p
                origAnnSnap = sel.snapshotGeometry()
                return
            }
        }

        for (k, hr) in selectionHandleRects() where hr.insetBy(dx: -5, dy: -5).contains(p) {
            dragMode = "resize:" + k
            dragOrigin = p
            origSelection = selection
            hideBars()
            return
        }

        if let hit = hitTestTopAnnotation(p) {
            selectedAnnotation = hit
            origAnnSnap = hit.snapshotGeometry()
            dragOrigin = p
            dragMode = "ann_move"
            needsDisplay = true
            return
        }

        let selBorderHit = selection.insetBy(dx: -6, dy: -6).contains(p) && !selection.insetBy(dx: 6, dy: 6).contains(p)
        if selBorderHit || event.modifierFlags.contains(.option) || (currentTool == .select && selection.contains(p)) {
            selectedAnnotation = nil
            dragMode = "move"
            dragOrigin = p
            origSelection = selection
            hideBars()
            return
        }

        if !selection.contains(p) {
            selectedAnnotation = nil
            if annotations.isEmpty {
                dragMode = "select"
                dragOrigin = p
                selection = CGRect(origin: p, size: .zero)
                hideBars()
            }
            needsDisplay = true
            return
        }

        if currentTool == .select {
            selectedAnnotation = nil
            needsDisplay = true
            return
        }

        if currentTool == .text {
            editingTextAnnotation = nil
            textInput.stringValue = ""
            let cp = clampToSelection(p)
            textInput.frame.origin = CGPoint(x: max(4, min(cp.x, bounds.width - textInput.frame.width - 4)),
                                             y: max(4, min(cp.y - 14, bounds.height - textInput.frame.height - 4)))
            textInput.isHidden = false
            window?.makeFirstResponder(textInput)
            return
        }

        selectedAnnotation = nil
        dragMode = "draw"
        let cp = clampToSelection(p)
        dragOrigin = cp
        let item = AnnotationItem(kind: currentTool)
        item.colorHex = currentColor
        item.strength = currentSize
        item.strokeWidthPx = strokeWidthPx
        item.blurRadiusPx = blurRadiusPx
        item.blurMode = currentBlurMode
        item.redactColorHex = config.resolvedRedactColorHex()
        item.startPoint = cp
        item.endPoint = cp
        item.bounds = CGRect(origin: cp, size: .zero)
        item.points = [cp]
        activeAnnotation = item
        needsDisplay = true
    }

    override func mouseDragged(with event: NSEvent) {
        guard let mode = dragMode else { return }
        let p = convert(event.locationInWindow, from: nil)
        lastMousePos = p

        if mode == "ocr_sub" {
            ocrSubRect = AnnotationItem.clampRect(AnnotationItem.normalizeRect(dragOrigin, p), maxW: bounds.width, maxH: bounds.height)
            needsDisplay = true
        } else if mode == "select" {
            selection = AnnotationItem.clampRect(AnnotationItem.normalizeRect(dragOrigin, p), maxW: bounds.width, maxH: bounds.height)
            needsDisplay = true
        } else if mode == "move" {
            let nx = max(0, min(origSelection.minX + (p.x - dragOrigin.x), bounds.width - origSelection.width))
            let ny = max(0, min(origSelection.minY + (p.y - dragOrigin.y), bounds.height - origSelection.height))
            selection = CGRect(x: nx, y: ny, width: origSelection.width, height: origSelection.height)
            invalidateBlurPreview()
            needsDisplay = true
        } else if mode == "ann_move", let sel = selectedAnnotation, let snap = origAnnSnap {
            sel.restoreGeometry(snap)
            sel.translate(dx: p.x - dragOrigin.x, dy: p.y - dragOrigin.y)
            if sel.kind == .blur { invalidateBlurPreview() }
            needsDisplay = true
        } else if mode.hasPrefix("ann_handle:"), let sel = selectedAnnotation, let snap = origAnnSnap {
            let h = String(mode.dropFirst("ann_handle:".count))
            sel.restoreGeometry(snap)
            let cp = clampToSelection(p)
            if sel.kind == .rect || sel.kind == .blur {
                var l = snap.bounds.minX, t = snap.bounds.minY, r = snap.bounds.maxX, b = snap.bounds.maxY
                if h.contains("l") { l = min(cp.x, r - 6) }
                if h.contains("r") { r = max(cp.x, l + 6) }
                if h.contains("t") { t = min(cp.y, b - 6) }
                if h.contains("b") { b = max(cp.y, t + 6) }
                sel.bounds = CGRect(x: l, y: t, width: r - l, height: b - t)
            } else if sel.kind == .arrow || sel.kind == .line {
                let shift = event.modifierFlags.contains(.shift)
                if h == "start" {
                    sel.startPoint = shift ? clampToSelection(OverlayCanvasView.snap45(snap.endPoint, cp)) : cp
                } else {
                    sel.endPoint = shift ? clampToSelection(OverlayCanvasView.snap45(snap.startPoint, cp)) : cp
                }
            }
            if sel.kind == .blur { invalidateBlurPreview() }
            needsDisplay = true
        } else if mode.hasPrefix("resize:") {
            let h = String(mode.dropFirst("resize:".count))
            var l = origSelection.minX, t = origSelection.minY, r = origSelection.maxX, b = origSelection.maxY
            let px = max(0, min(p.x, bounds.width))
            let py = max(0, min(p.y, bounds.height))
            if h.contains("l") { l = min(px, r - 10) }
            if h.contains("r") { r = max(px, l + 10) }
            if h.contains("t") { t = min(py, b - 10) }
            if h.contains("b") { b = max(py, t + 10) }
            selection = CGRect(x: l, y: t, width: r - l, height: b - t)
            invalidateBlurPreview()
            needsDisplay = true
        } else if mode == "draw", let act = activeAnnotation {
            var cp = clampToSelection(p)
            if act.kind == .arrow || act.kind == .line {
                if event.modifierFlags.contains(.shift) {
                    cp = clampToSelection(OverlayCanvasView.snap45(dragOrigin, cp))
                }
                act.endPoint = cp
            } else if act.kind == .rect || act.kind == .blur {
                act.bounds = AnnotationItem.normalizeRect(dragOrigin, cp)
            } else if act.kind == .freehand {
                if let last = act.points.last, hypot(last.x - cp.x, last.y - cp.y) >= 2 {
                    act.points.append(cp)
                }
            }
            needsDisplay = true
        }
    }

    override func mouseUp(with event: NSEvent) {
        guard let mode = dragMode else { return }
        dragMode = nil
        if mode == "ocr_sub" {
            ocrSubRegionMode = false
            let sub = ocrSubRect
            ocrSubRect = .zero
            if sub.width >= 8 && sub.height >= 8 {
                transcribeRectAndClose(sub)
                return
            }
            positionBars()
            needsDisplay = true
        } else if mode == "select" {
            if selection.width < 8 || selection.height < 8 {
                hasSelection = false
                selection = .zero
                hideBars()
            } else if autoTranscribe {
                transcribeAndClose()
                return
            } else {
                positionBars()
            }
            needsDisplay = true
        } else if mode == "move" || mode.hasPrefix("resize:") {
            if selection.width >= 8 && selection.height >= 8 { positionBars() }
            needsDisplay = true
        } else if mode == "ann_move" || mode.hasPrefix("ann_handle:") {
            origAnnSnap = nil
            needsDisplay = true
        } else if mode == "draw", let item = activeAnnotation {
            activeAnnotation = nil
            if item.isMeaningful() {
                annotations.append(item)
                selectedAnnotation = item
                redoStack.removeAll()
                undoBtn.isEnabled = true
                if item.kind == .blur { invalidateBlurPreview() }
            }
            needsDisplay = true
        }
    }

    override func scrollWheel(with event: NSEvent) {
        guard hasSelection else { return }
        let dir = event.scrollingDeltaY > 0 ? 1 : (event.scrollingDeltaY < 0 ? -1 : 0)
        if dir == 0 { return }
        if currentTool == .blur {
            blurRadiusPx = max(8, min(36, blurRadiusPx + CGFloat(dir * 3)))
        } else {
            let step: CGFloat = strokeWidthPx >= 8 ? 2 : 1
            strokeWidthPx = max(2, min(24, strokeWidthPx + CGFloat(dir) * step))
        }
        lastMousePos = convert(event.locationInWindow, from: nil)
        showWidthPreview = true
        widthPreviewTimer?.invalidate()
        widthPreviewTimer = Timer.scheduledTimer(withTimeInterval: 0.9, repeats: false) { [weak self] _ in
            self?.showWidthPreview = false
            self?.needsDisplay = true
        }
        needsDisplay = true
    }

    func control(_ control: NSControl, textView: NSTextView, doCommandBy commandSelector: Selector) -> Bool {
        if commandSelector == #selector(NSResponder.insertNewline(_:)) {
            commitTextInput()
            return true
        }
        if commandSelector == #selector(NSResponder.cancelOperation(_:)) {
            textInput.isHidden = true
            editingTextAnnotation = nil
            window?.makeFirstResponder(self)
            return true
        }
        return false
    }

    private func commitTextInput() {
        guard !textInput.isHidden else { return }
        let txt = textInput.stringValue.trimmingCharacters(in: .whitespacesAndNewlines)
        let origin = textInput.frame.origin
        textInput.isHidden = true
        if let edit = editingTextAnnotation {
            if !txt.isEmpty {
                edit.textValue = txt
                selectedAnnotation = edit
            } else {
                annotations.removeAll { $0 === edit }
                if selectedAnnotation === edit { selectedAnnotation = nil }
                undoBtn.isEnabled = !annotations.isEmpty
            }
            editingTextAnnotation = nil
            needsDisplay = true
        } else if !txt.isEmpty {
            let item = AnnotationItem(kind: .text)
            item.startPoint = CGPoint(x: origin.x, y: origin.y + 18)
            item.textValue = txt
            item.colorHex = currentColor
            item.strength = currentSize
            item.strokeWidthPx = strokeWidthPx
            annotations.append(item)
            selectedAnnotation = item
            redoStack.removeAll()
            undoBtn.isEnabled = true
            needsDisplay = true
        }
        window?.makeFirstResponder(self)
    }

    override func keyDown(with event: NSEvent) {
        if event.keyCode == 53 { // Esc
            if ocrSubRegionMode {
                ocrSubRegionMode = false
                ocrSubRect = .zero
                dragMode = nil
                positionBars()
                needsDisplay = true
                return
            }
            if selectedAnnotation != nil {
                selectedAnnotation = nil
                needsDisplay = true
                return
            }
            cancelCapture()
            return
        }
        if (event.keyCode == 51 || event.keyCode == 117), let sel = selectedAnnotation { // Delete / Forward Delete
            if let idx = annotations.firstIndex(where: { $0 === sel }) {
                let rem = annotations.remove(at: idx)
                redoStack.append(rem)
                if rem.kind == .blur { invalidateBlurPreview() }
                undoBtn.isEnabled = !annotations.isEmpty
            }
            selectedAnnotation = nil
            needsDisplay = true
            return
        }
        if let sel = selectedAnnotation, [123, 124, 125, 126].contains(Int(event.keyCode)) {
            let step: CGFloat = event.modifierFlags.contains(.shift) ? 10 : 1
            let dx: CGFloat = event.keyCode == 123 ? -step : (event.keyCode == 124 ? step : 0)
            let dy: CGFloat = event.keyCode == 126 ? -step : (event.keyCode == 125 ? step : 0)
            sel.translate(dx: dx, dy: dy)
            if sel.kind == .blur { invalidateBlurPreview() }
            needsDisplay = true
            return
        }

        let cmd = event.modifierFlags.contains(.command)
        let chars = (event.charactersIgnoringModifiers ?? "").lowercased()
        if cmd {
            if chars == "z" { undo(); return }
            if chars == "c" { copyAndClose(); return }
            if chars == "s" { saveAndClose(); return }
            if chars == "a" { hasSelection = true; selection = bounds; positionBars(); needsDisplay = true; return }
        } else {
            switch chars {
            case "v": setTool(.select); return
            case "p": setTool(.freehand); return
            case "l": setTool(.line); return
            case "a": setTool(.arrow); return
            case "r": setTool(.rect); return
            case "b": setTool(.blur); return
            case "t": setTool(.text); return
            case "o":
                if event.modifierFlags.contains(.shift) && hasSelection && selection.width >= 8 && selection.height >= 8 {
                    enterOcrSubRegionMode()
                } else if !hasSelection || selection.width < 8 || selection.height < 8 {
                    autoTranscribe = true
                    needsDisplay = true
                } else {
                    transcribeAndClose()
                }
                return
            default:
                if event.keyCode == 36 || event.keyCode == 76 { copyAndClose(); return }
            }
        }
        super.keyDown(with: event)
    }

    private func undo() {
        guard let item = annotations.popLast() else { return }
        if selectedAnnotation === item { selectedAnnotation = nil }
        redoStack.append(item)
        if item.kind == .blur { invalidateBlurPreview() }
        undoBtn.isEnabled = !annotations.isEmpty
        needsDisplay = true
    }

    private func effectiveCrop() -> CGRect {
        if hasSelection && selection.width >= 2 && selection.height >= 2 { return selection }
        return bounds
    }

    private func transcribeAndClose() {
        transcribeRectAndClose(effectiveCrop())
    }

    private func transcribeRectAndClose(_ viewRect: CGRect) {
        if !textInput.isHidden { commitTextInput() }
        guard let base = desktopCG else { return }
        let imgRect = toImageRect(viewRect)
        let imgAnns = toImageAnnotations()
        guard let cropped = Renderer.applyBlursToCrop(baseImage: base, crop: imgRect, annotations: imgAnns) else { return }
        cleanupAndHide()
        onTranscribeRequested?(cropped)
    }

    private func copyAndClose() {
        if !textInput.isHidden { commitTextInput() }
        guard let base = desktopCG else { return }
        let imgRect = toImageRect(effectiveCrop())
        let imgAnns = toImageAnnotations()
        guard let rendered = Renderer.renderAnnotated(baseImage: base, crop: imgRect, annotations: imgAnns) else { return }
        Renderer.copyToClipboard(image: rendered)
        let dims = "\(rendered.width) × \(rendered.height) px"
        cleanupAndHide()
        onFinishedCopy?(dims)
    }

    private func saveAndClose() {
        if !textInput.isHidden { commitTextInput() }
        guard let base = desktopCG else { return }
        let imgRect = toImageRect(effectiveCrop())
        let imgAnns = toImageAnnotations()
        let df = DateFormatter()
        df.dateFormat = "yyyy-MM-dd_HH-mm-ss"
        let defName = "\(I18n.t("file_prefix_capture"))\(df.string(from: Date())).png"
        let dir = config.resolvedSaveDir()
        var targetUrl = URL(fileURLWithPath: dir).appendingPathComponent(defName)

        if !config.quickSave {
            hideBars()
            let sp = NSSavePanel()
            sp.title = I18n.t("dlg_save_png_title")
            sp.nameFieldStringValue = defName
            sp.directoryURL = URL(fileURLWithPath: dir)
            sp.canCreateDirectories = true
            let resp = sp.runModal()
            if resp != .OK || sp.url == nil {
                positionBars()
                return
            }
            targetUrl = sp.url!
            config.saveDir = targetUrl.deletingLastPathComponent().path
            config.save()
        }
        try? Renderer.exportPng(baseImage: base, crop: imgRect, annotations: imgAnns, to: targetUrl)
        cleanupAndHide()
        onFinishedSave?(targetUrl.path)
    }

    private func cancelCapture() {
        cleanupAndHide()
        onCancelled?()
    }

    private func cleanupAndHide() {
        widthPreviewTimer?.invalidate()
        widthPreviewTimer = nil
        showWidthPreview = false
        textInput.isHidden = true
        hideBars()
        window?.orderOut(nil)
        desktopCG = nil
        desktopNS = nil
        invalidateBlurPreview()
    }
}

final class OverlayCoordinator {
    static func verifyToolbarLayout() throws {
        try OverlayCanvasView(config: AppConfig()).verifyToolbarLayout()
    }
    private var window: CaptureOverlayWindow?
    private var canvas: OverlayCanvasView?
    private let config: AppConfig

    var onFinishedCopy: ((String) -> Void)?
    var onFinishedSave: ((String) -> Void)?
    var onTranscribeRequested: ((CGImage) -> Void)?
    var onCancelled: (() -> Void)?

    init(config: AppConfig) {
        self.config = config
    }

    var isVisible: Bool { return window?.isVisible ?? false }

    func refreshLocale() {
        canvas?.refreshLocale()
    }

    func showCapture(autoTranscribe: Bool) {
        guard !isVisible else { return }
        guard let cap = Renderer.captureFullDesktop() else { return }
        let cv = canvas ?? OverlayCanvasView(config: config)
        cv.refreshLocale()
        cv.onFinishedCopy = { [weak self] dims in self?.onFinishedCopy?(dims) }
        cv.onFinishedSave = { [weak self] path in self?.onFinishedSave?(path) }
        cv.onTranscribeRequested = { [weak self] img in self?.onTranscribeRequested?(img) }
        cv.onCancelled = { [weak self] in self?.onCancelled?() }
        self.canvas = cv

        let w = window ?? CaptureOverlayWindow(
            contentRect: cap.bounds,
            styleMask: [.borderless],
            backing: .buffered,
            defer: false
        )
        w.level = .screenSaver
        w.isOpaque = false
        w.backgroundColor = .clear
        w.hasShadow = false
        w.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        w.setFrame(cap.bounds, display: false)
        cv.frame = NSRect(origin: .zero, size: cap.bounds.size)
        w.contentView = cv
        self.window = w

        cv.start(shot: cap.image, union: cap.bounds, autoTranscribe: autoTranscribe)
        NSApp.activate(ignoringOtherApps: true)
        w.makeKeyAndOrderFront(nil)
        w.makeFirstResponder(cv)
    }
}
