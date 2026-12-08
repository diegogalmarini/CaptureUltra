import Foundation
import CoreGraphics

enum ToolKind: Int, Codable {
    case freehand = 0
    case line = 1
    case arrow = 2
    case rect = 3
    case blur = 4
    case text = 5
    case select = 6
}

enum BlurKind: Int, Codable {
    case gaussian = 0
    case pixelate = 1
}

struct CodablePoint: Codable {
    var x: CGFloat
    var y: CGFloat
    var cgPoint: CGPoint { return CGPoint(x: x, y: y) }
    init(_ p: CGPoint) { self.x = p.x; self.y = p.y }
    init(x: CGFloat, y: CGFloat) { self.x = x; self.y = y }
}

struct CodableRect: Codable {
    var x: CGFloat
    var y: CGFloat
    var width: CGFloat
    var height: CGFloat
    var cgRect: CGRect { return CGRect(x: x, y: y, width: width, height: height) }
    init(_ r: CGRect) { self.x = r.origin.x; self.y = r.origin.y; self.width = r.size.width; self.height = r.size.height }
    init(x: CGFloat, y: CGFloat, width: CGFloat, height: CGFloat) {
        self.x = x; self.y = y; self.width = width; self.height = height
    }
}

final class AnnotationItem {
    var kind: ToolKind
    var blurMode: BlurKind = .gaussian
    var strength: Int = 2
    var strokeWidthPx: CGFloat = 5
    var blurRadiusPx: CGFloat = 18
    var colorHex: String = "#F25C05"
    var bounds: CGRect = .zero
    var startPoint: CGPoint = .zero
    var endPoint: CGPoint = .zero
    var points: [CGPoint] = []
    var textValue: String = ""

    init(kind: ToolKind) {
        self.kind = kind
    }

    static func normalizeRect(_ a: CGPoint, _ b: CGPoint) -> CGRect {
        let left = min(a.x, b.x)
        let top = min(a.y, b.y)
        let w = abs(b.x - a.x)
        let h = abs(b.y - a.y)
        return CGRect(x: left, y: top, width: w, height: h)
    }

    static func clampRect(_ r: CGRect, maxW: CGFloat, maxH: CGFloat) -> CGRect {
        let x1 = max(0, min(r.minX, maxW))
        let y1 = max(0, min(r.minY, maxH))
        let x2 = max(0, min(r.maxX, maxW))
        let y2 = max(0, min(r.maxY, maxH))
        return CGRect(x: x1, y: y1, width: max(0, x2 - x1), height: max(0, y2 - y1))
    }

    func isMeaningful() -> Bool {
        switch kind {
        case .arrow, .line:
            let dx = endPoint.x - startPoint.x
            let dy = endPoint.y - startPoint.y
            return (dx * dx + dy * dy) >= 16
        case .blur, .rect:
            return bounds.width >= 6 && bounds.height >= 6
        case .freehand:
            return points.count >= 2
        case .text:
            return !textValue.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
        case .select:
            return false
        }
    }

    func translate(dx: CGFloat, dy: CGFloat) {
        switch kind {
        case .arrow, .line:
            startPoint = CGPoint(x: startPoint.x + dx, y: startPoint.y + dy)
            endPoint = CGPoint(x: endPoint.x + dx, y: endPoint.y + dy)
        case .rect, .blur:
            bounds = bounds.offsetBy(dx: dx, dy: dy)
        case .freehand:
            points = points.map { CGPoint(x: $0.x + dx, y: $0.y + dy) }
        case .text:
            startPoint = CGPoint(x: startPoint.x + dx, y: startPoint.y + dy)
        case .select:
            break
        }
    }

    func snapshotGeometry() -> AnnotationItem {
        let snap = AnnotationItem(kind: kind)
        snap.bounds = bounds
        snap.startPoint = startPoint
        snap.endPoint = endPoint
        snap.points = points
        return snap
    }

    func restoreGeometry(_ snap: AnnotationItem) {
        bounds = snap.bounds
        startPoint = snap.startPoint
        endPoint = snap.endPoint
        points = snap.points
    }

    func visualBounds() -> CGRect {
        switch kind {
        case .rect, .blur:
            return bounds
        case .arrow, .line:
            return AnnotationItem.normalizeRect(startPoint, endPoint)
        case .freehand:
            guard let first = points.first else { return .zero }
            var minX = first.x
            var minY = first.y
            var maxX = first.x
            var maxY = first.y
            for pt in points.dropFirst() {
                minX = min(minX, pt.x)
                minY = min(minY, pt.y)
                maxX = max(maxX, pt.x)
                maxY = max(maxY, pt.y)
            }
            return CGRect(x: minX, y: minY, width: max(4, maxX - minX), height: max(4, maxY - minY))
        case .text:
            return CGRect(x: startPoint.x, y: startPoint.y - 22, width: 80, height: 24)
        case .select:
            return .zero
        }
    }
}

struct AppConfig: Codable {
    var saveDir: String
    var quickSave: Bool
    var defaultColor: String
    var defaultBlurMode: String
    var defaultBlurStrength: Int
    var defaultStrokeSize: Int
    var ocrLanguage: String
    var ocrAutoCopy: Bool
    var uiLanguage: String?

    init() {
        saveDir = AppConfig.defaultSaveDir()
        quickSave = false
        defaultColor = "#F25C05"
        defaultBlurMode = "gaussian"
        defaultBlurStrength = 2
        defaultStrokeSize = 2
        ocrLanguage = "auto"
        ocrAutoCopy = true
        uiLanguage = "auto"
    }

    func resolvedUiLanguage() -> String {
        let trimmed = (uiLanguage ?? "").trimmingCharacters(in: .whitespacesAndNewlines)
        return trimmed.isEmpty ? "auto" : trimmed
    }

    static func defaultConfigURL() -> URL {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
            ?? FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Library/Application Support")
        return base.appendingPathComponent("CaptureUltra", isDirectory: true).appendingPathComponent("config.json")
    }

    static func defaultSaveDir() -> String {
        let desktop = FileManager.default.urls(for: .desktopDirectory, in: .userDomainMask).first
            ?? FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Desktop")
        return desktop.appendingPathComponent("CaptureUltra", isDirectory: true).path
    }

    func resolvedSaveDir() -> String {
        let trimmed = saveDir.trimmingCharacters(in: .whitespacesAndNewlines)
        return trimmed.isEmpty ? AppConfig.defaultSaveDir() : trimmed
    }

    func resolvedBlurMode() -> BlurKind {
        return defaultBlurMode.lowercased() == "pixelate" ? .pixelate : .gaussian
    }

    static func load() -> AppConfig {
        let url = defaultConfigURL()
        guard let data = try? Data(contentsOf: url),
              let cfg = try? JSONDecoder().decode(AppConfig.self, from: data) else {
            return AppConfig()
        }
        return cfg
    }

    func save() {
        let url = AppConfig.defaultConfigURL()
        try? FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
        let enc = JSONEncoder()
        enc.outputFormatting = [.prettyPrinted]
        if let data = try? enc.encode(self) {
            try? data.write(to: url, options: .atomic)
        }
    }
}
