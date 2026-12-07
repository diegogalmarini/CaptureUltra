import Cocoa
import CoreImage

enum Renderer {
    static let ciContext = CIContext(options: [
        .useSoftwareRenderer: ProcessInfo.processInfo.environment["GITHUB_ACTIONS"] != nil
    ])

    static func parseColor(_ hex: String) -> NSColor {
        var clean = hex.trimmingCharacters(in: .whitespacesAndNewlines)
        if clean.hasPrefix("#") { clean.removeFirst() }
        if clean.count == 6, let val = UInt32(clean, radix: 16) {
            let r = CGFloat((val >> 16) & 0xFF) / 255.0
            let g = CGFloat((val >> 8) & 0xFF) / 255.0
            let b = CGFloat(val & 0xFF) / 255.0
            return NSColor(srgbRed: r, green: g, blue: b, alpha: 1.0)
        }
        return NSColor(srgbRed: 242.0 / 255.0, green: 92.0 / 255.0, blue: 5.0 / 255.0, alpha: 1.0)
    }

    static func strengthToStroke(_ strength: Int) -> CGFloat {
        switch strength {
        case 1: return 3
        case 3: return 11
        default: return 6
        }
    }

    static func strengthToFontSize(_ strength: Int) -> CGFloat {
        switch strength {
        case 1: return 16
        case 3: return 28
        default: return 21
        }
    }

    static func captureFullDesktop() -> (image: CGImage, bounds: CGRect)? {
        let screens = NSScreen.screens
        guard !screens.isEmpty else { return nil }
        var union = screens[0].frame
        for s in screens.dropFirst() {
            union = union.union(s.frame)
        }
        guard let shot = CGWindowListCreateImage(CGRect.infinite, .optionOnScreenOnly, kCGNullWindowID, [.bestResolution]) else {
            if let mainShot = CGDisplayCreateImage(CGMainDisplayID()) {
                return (mainShot, screens[0].frame)
            }
            return nil
        }
        return (shot, union)
    }

    static func applyBlursToCrop(baseImage: CGImage, crop: CGRect, annotations: [AnnotationItem]) -> CGImage? {
        let imgW = CGFloat(baseImage.width)
        let imgH = CGFloat(baseImage.height)
        let clamped = AnnotationItem.clampRect(crop, maxW: imgW, maxH: imgH).integral
        guard clamped.width >= 1, clamped.height >= 1 else { return nil }
        guard let cropped = baseImage.cropping(to: clamped) else { return nil }

        let blurs = annotations.filter { $0.kind == .blur && $0.bounds.width >= 2 && $0.bounds.height >= 2 }
        if blurs.isEmpty { return cropped }

        var working = CIImage(cgImage: cropped)
        let cropSize = CGSize(width: cropped.width, height: cropped.height)

        for ann in blurs {
            let local = CGRect(
                x: ann.bounds.origin.x - clamped.origin.x,
                y: ann.bounds.origin.y - clamped.origin.y,
                width: ann.bounds.width,
                height: ann.bounds.height
            )
            let clippedLocal = local.intersection(CGRect(origin: .zero, size: cropSize)).integral
            guard clippedLocal.width >= 2, clippedLocal.height >= 2 else { continue }

            // Convert top-down coordinates to CoreImage bottom-up coordinates
            let ciRect = CGRect(
                x: clippedLocal.origin.x,
                y: cropSize.height - clippedLocal.maxY,
                width: clippedLocal.width,
                height: clippedLocal.height
            )

            let filtered: CIImage
            if ann.blurMode == .pixelate {
                let scale = ann.blurRadiusPx >= 8 ? max(6.0, min(28.0, ann.blurRadiusPx * 0.72)) : CGFloat(ann.strength * 6 + 6)
                let pix = CIFilter(name: "CIPixellate")
                pix?.setValue(working.clampedToExtent(), forKey: kCIInputImageKey)
                pix?.setValue(scale, forKey: kCIInputScaleKey)
                pix?.setValue(CIVector(x: ciRect.midX, y: ciRect.midY), forKey: kCIInputCenterKey)
                filtered = (pix?.outputImage ?? working).cropped(to: ciRect)
            } else {
                let radius = ann.blurRadiusPx >= 8 ? ann.blurRadiusPx * 0.85 : CGFloat(ann.strength * 8 + 4)
                let blur = CIFilter(name: "CIGaussianBlur")
                blur?.setValue(working.clampedToExtent(), forKey: kCIInputImageKey)
                blur?.setValue(radius, forKey: kCIInputRadiusKey)
                filtered = (blur?.outputImage ?? working).cropped(to: ciRect)
            }

            let comp = CIFilter(name: "CISourceOverCompositing")
            comp?.setValue(filtered, forKey: kCIInputImageKey)
            comp?.setValue(working, forKey: kCIInputBackgroundImageKey)
            if let out = comp?.outputImage?.cropped(to: CGRect(origin: .zero, size: cropSize)) {
                working = out
            }
        }

        return ciContext.createCGImage(working, from: CGRect(origin: .zero, size: cropSize)) ?? cropped
    }

    static func drawVectorAnnotation(cg: CGContext, ann: AnnotationItem, offsetX: CGFloat, offsetY: CGFloat, flippedCoords: Bool) {
        if ann.kind == .blur || ann.kind == .select { return }
        let color = parseColor(ann.colorHex).cgColor
        let width: CGFloat = ann.strokeWidthPx >= 2 ? ann.strokeWidthPx : max(2, strengthToStroke(ann.strength))

        cg.saveGState()
        cg.setShouldAntialias(true)
        cg.setStrokeColor(color)
        cg.setFillColor(color)
        cg.setLineWidth(width)
        cg.setLineCap(.round)
        cg.setLineJoin(.round)

        switch ann.kind {
        case .line:
            cg.move(to: CGPoint(x: ann.startPoint.x - offsetX, y: ann.startPoint.y - offsetY))
            cg.addLine(to: CGPoint(x: ann.endPoint.x - offsetX, y: ann.endPoint.y - offsetY))
            cg.strokePath()

        case .arrow:
            let x1 = ann.startPoint.x - offsetX
            let y1 = ann.startPoint.y - offsetY
            let x2 = ann.endPoint.x - offsetX
            let y2 = ann.endPoint.y - offsetY
            let dx = x2 - x1
            let dy = y2 - y1
            let len = hypot(dx, dy)
            guard len >= 2 else { break }

            let headLen = min(max(14, width * 3.6), len * 0.55)
            let headHalfW = headLen * 0.48
            let ux = dx / len
            let uy = dy / len
            let px = -uy
            let py = ux

            cg.move(to: CGPoint(x: x1, y: y1))
            cg.addLine(to: CGPoint(x: x2 - ux * headLen * 0.72, y: y2 - uy * headLen * 0.72))
            cg.strokePath()

            let baseCx = x2 - ux * headLen
            let baseCy = y2 - uy * headLen
            cg.beginPath()
            cg.move(to: CGPoint(x: x2, y: y2))
            cg.addLine(to: CGPoint(x: baseCx + px * headHalfW, y: baseCy + py * headHalfW))
            cg.addLine(to: CGPoint(x: x2 - ux * headLen * 0.78, y: y2 - uy * headLen * 0.78))
            cg.addLine(to: CGPoint(x: baseCx - px * headHalfW, y: baseCy - py * headHalfW))
            cg.closePath()
            cg.fillPath()

        case .rect:
            let r = ann.bounds.offsetBy(dx: -offsetX, dy: -offsetY)
            if r.width >= 2 && r.height >= 2 {
                let rad = min(6, min(r.width * 0.25, r.height * 0.25))
                let path = CGPath(roundedRect: r, cornerWidth: rad, cornerHeight: rad, transform: nil)
                cg.addPath(path)
                cg.strokePath()
            }

        case .freehand:
            if ann.points.count >= 2 {
                cg.move(to: CGPoint(x: ann.points[0].x - offsetX, y: ann.points[0].y - offsetY))
                for p in ann.points.dropFirst() {
                    cg.addLine(to: CGPoint(x: p.x - offsetX, y: p.y - offsetY))
                }
                cg.strokePath()
            }

        case .text:
            let txt = ann.textValue.trimmingCharacters(in: .whitespacesAndNewlines)
            guard !txt.isEmpty else { break }
            let fsize: CGFloat = ann.strokeWidthPx >= 2
                ? max(12, min(48, 12 + ann.strokeWidthPx * 2))
                : strengthToFontSize(ann.strength)
            let font = NSFont.boldSystemFont(ofSize: fsize)
            let nsCol = parseColor(ann.colorHex)
            let brightness = nsCol.usingColorSpace(.sRGB)?.brightnessComponent ?? 0.5
            let shadowCol = brightness > 0.4
                ? NSColor(white: 0, alpha: 0.6)
                : NSColor(white: 1, alpha: 0.65)
            let tx = ann.startPoint.x - offsetX
            let ty = ann.startPoint.y - offsetY - fsize

            NSGraphicsContext.saveGraphicsState()
            NSGraphicsContext.current = NSGraphicsContext(cgContext: cg, flipped: flippedCoords)
            (txt as NSString).draw(at: NSPoint(x: tx + 1.5, y: ty + 1.5), withAttributes: [
                .font: font,
                .foregroundColor: shadowCol
            ])
            (txt as NSString).draw(at: NSPoint(x: tx, y: ty), withAttributes: [
                .font: font,
                .foregroundColor: nsCol
            ])
            NSGraphicsContext.restoreGraphicsState()

        case .blur, .select:
            break
        }
        cg.restoreGState()
    }

    static func renderAnnotated(baseImage: CGImage, crop: CGRect, annotations: [AnnotationItem]) -> CGImage? {
        guard let blurred = applyBlursToCrop(baseImage: baseImage, crop: crop, annotations: annotations) else {
            return nil
        }
        let w = blurred.width
        let h = blurred.height
        guard let cs = CGColorSpace(name: CGColorSpace.sRGB),
              let cg = CGContext(
                data: nil,
                width: w,
                height: h,
                bitsPerComponent: 8,
                bytesPerRow: w * 4,
                space: cs,
                bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
              ) else {
            return blurred
        }

        cg.draw(blurred, in: CGRect(x: 0, y: 0, width: w, height: h))

        let clamped = AnnotationItem.clampRect(crop, maxW: CGFloat(baseImage.width), maxH: CGFloat(baseImage.height)).integral
        cg.saveGState()
        cg.translateBy(x: 0, y: CGFloat(h))
        cg.scaleBy(x: 1, y: -1)
        for ann in annotations {
            drawVectorAnnotation(cg: cg, ann: ann, offsetX: clamped.origin.x, offsetY: clamped.origin.y, flippedCoords: true)
        }
        cg.restoreGState()

        return cg.makeImage() ?? blurred
    }

    static func exportPng(baseImage: CGImage, crop: CGRect, annotations: [AnnotationItem], to url: URL) throws {
        guard let img = renderAnnotated(baseImage: baseImage, crop: crop, annotations: annotations) else {
            throw NSError(domain: "CaptureUltra", code: 1, userInfo: [NSLocalizedDescriptionKey: "Render failed"])
        }
        let rep = NSBitmapImageRep(cgImage: img)
        guard let pngData = rep.representation(using: .png, properties: [:]) else {
            throw NSError(domain: "CaptureUltra", code: 2, userInfo: [NSLocalizedDescriptionKey: "PNG encoding failed"])
        }
        try FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
        try pngData.write(to: url, options: .atomic)
    }

    static func copyToClipboard(image: CGImage) {
        let nsImage = NSImage(cgImage: image, size: NSSize(width: image.width, height: image.height))
        let pb = NSPasteboard.general
        pb.clearContents()
        pb.writeObjects([nsImage])
    }
}
