import Cocoa
import CoreImage
import ImageIO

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

    /// Color RGB opaco del tapado. Valores no válidos caen a negro; el alfa de
    /// un "#AARRGGBB" se descarta porque el tapado siempre es opaco.
    static func parseRedactColor(_ hex: String) -> (r: UInt8, g: UInt8, b: UInt8) {
        var clean = hex.trimmingCharacters(in: .whitespacesAndNewlines)
        if clean.hasPrefix("#") { clean.removeFirst() }
        if clean.count == 8 { clean.removeFirst(2) }
        guard clean.count == 6, let val = UInt32(clean, radix: 16) else { return (0, 0, 0) }
        return (UInt8((val >> 16) & 0xFF), UInt8((val >> 8) & 0xFF), UInt8(val & 0xFF))
    }

    /// Bloque efectivo: nunca menor que el elegido ni que un tercio del alto,
    /// para que una línea de texto quede como mucho en tres filas de bloques.
    static func effectivePixelBlock(chosen: Int, rectHeight: Int) -> Int {
        let byHeight = Int((Double(rectHeight) / 3.0).rounded(.up))
        return max(2, chosen, byHeight)
    }

    /// Bloque elegido a partir del tamaño del pincel (mismo criterio que antes).
    static func chosenPixelBlock(_ ann: AnnotationItem) -> Int {
        let scale = ann.blurRadiusPx >= 8 ? max(6.0, min(28.0, ann.blurRadiusPx * 0.72)) : CGFloat(ann.strength * 6 + 6)
        return Int(scale.rounded())
    }

    /// Copia la imagen a un búfer RGBA8 propio en su mismo espacio de color RGB.
    private static func makeRGBAContext(for image: CGImage) -> CGContext? {
        let w = image.width
        let h = image.height
        func make(_ space: CGColorSpace?) -> CGContext? {
            guard let space = space, space.model == .rgb else { return nil }
            return CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                             space: space, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)
        }
        guard let ctx = make(image.colorSpace) ?? make(CGColorSpace(name: CGColorSpace.sRGB)) else { return nil }
        ctx.interpolationQuality = .none
        ctx.draw(image, in: CGRect(x: 0, y: 0, width: w, height: h))
        return ctx
    }

    /// Rellena el rectángulo (coordenadas de arriba abajo) con un color opaco.
    static func redactRegion(_ image: CGImage, rect: CGRect, hex: String) -> CGImage? {
        guard let ctx = makeRGBAContext(for: image), let raw = ctx.data else { return nil }
        let c = parseRedactColor(hex)
        let bpr = ctx.bytesPerRow
        let buf = raw.bindMemory(to: UInt8.self, capacity: bpr * image.height)
        let x0 = max(0, Int(rect.minX)), x1 = min(image.width, Int(rect.maxX))
        let y0 = max(0, Int(rect.minY)), y1 = min(image.height, Int(rect.maxY))
        guard x1 > x0, y1 > y0 else { return image }
        for y in y0..<y1 {
            var p = y * bpr + x0 * 4
            for _ in x0..<x1 {
                buf[p] = c.r
                buf[p + 1] = c.g
                buf[p + 2] = c.b
                buf[p + 3] = 255
                p += 4
            }
        }
        return ctx.makeImage()
    }

    /// Pixelado por bloques: cada bloque es la media exacta de sus píxeles.
    /// No se usa CIPixellate, que toma una muestra por bloque y deja la rejilla
    /// centrada en el rectángulo en lugar de alineada con él.
    static func pixelateRegion(_ image: CGImage, rect: CGRect, block: Int) -> CGImage? {
        guard block >= 1, let ctx = makeRGBAContext(for: image), let raw = ctx.data else { return nil }
        let bpr = ctx.bytesPerRow
        let buf = raw.bindMemory(to: UInt8.self, capacity: bpr * image.height)
        let x0 = max(0, Int(rect.minX)), x1 = min(image.width, Int(rect.maxX))
        let y0 = max(0, Int(rect.minY)), y1 = min(image.height, Int(rect.maxY))
        guard x1 > x0, y1 > y0 else { return image }
        var by = y0
        while by < y1 {
            let bh = min(block, y1 - by)
            var bx = x0
            while bx < x1 {
                let bw = min(block, x1 - bx)
                var s0 = 0, s1 = 0, s2 = 0, s3 = 0
                for y in by..<(by + bh) {
                    var p = y * bpr + bx * 4
                    for _ in 0..<bw {
                        s0 += Int(buf[p]); s1 += Int(buf[p + 1]); s2 += Int(buf[p + 2]); s3 += Int(buf[p + 3])
                        p += 4
                    }
                }
                let n = bw * bh
                let m0 = UInt8((s0 + n / 2) / n), m1 = UInt8((s1 + n / 2) / n)
                let m2 = UInt8((s2 + n / 2) / n), m3 = UInt8((s3 + n / 2) / n)
                for y in by..<(by + bh) {
                    var p = y * bpr + bx * 4
                    for _ in 0..<bw {
                        buf[p] = m0; buf[p + 1] = m1; buf[p + 2] = m2; buf[p + 3] = m3
                        p += 4
                    }
                }
                bx += block
            }
            by += block
        }
        return ctx.makeImage()
    }

    private static func gaussianRegion(_ image: CGImage, rect: CGRect, radius: CGFloat) -> CGImage? {
        let size = CGSize(width: image.width, height: image.height)
        // CoreImage usa coordenadas de abajo arriba
        let ciRect = CGRect(x: rect.origin.x, y: size.height - rect.maxY, width: rect.width, height: rect.height)
        let working = CIImage(cgImage: image)
        let blur = CIFilter(name: "CIGaussianBlur")
        blur?.setValue(working.clampedToExtent(), forKey: kCIInputImageKey)
        blur?.setValue(radius, forKey: kCIInputRadiusKey)
        let filtered = (blur?.outputImage ?? working).cropped(to: ciRect)
        let comp = CIFilter(name: "CISourceOverCompositing")
        comp?.setValue(filtered, forKey: kCIInputImageKey)
        comp?.setValue(working, forKey: kCIInputBackgroundImageKey)
        guard let out = comp?.outputImage?.cropped(to: CGRect(origin: .zero, size: size)) else { return nil }
        return ciContext.createCGImage(out, from: CGRect(origin: .zero, size: size))
    }

    static func applyBlursToCrop(baseImage: CGImage, crop: CGRect, annotations: [AnnotationItem]) -> CGImage? {
        let imgW = CGFloat(baseImage.width)
        let imgH = CGFloat(baseImage.height)
        let clamped = AnnotationItem.clampRect(crop, maxW: imgW, maxH: imgH).integral
        guard clamped.width >= 1, clamped.height >= 1 else { return nil }
        guard let cropped = baseImage.cropping(to: clamped) else { return nil }

        let blurs = annotations.filter { $0.kind == .blur && $0.bounds.width >= 2 && $0.bounds.height >= 2 }
        if blurs.isEmpty { return cropped }

        let cropSize = CGSize(width: cropped.width, height: cropped.height)
        var current: CGImage = cropped

        for ann in blurs {
            let local = CGRect(
                x: ann.bounds.origin.x - clamped.origin.x,
                y: ann.bounds.origin.y - clamped.origin.y,
                width: ann.bounds.width,
                height: ann.bounds.height
            )
            let clippedLocal = local.intersection(CGRect(origin: .zero, size: cropSize)).integral
            guard clippedLocal.width >= 2, clippedLocal.height >= 2 else { continue }

            let next: CGImage?
            switch ann.blurMode {
            case .redact:
                next = redactRegion(current, rect: clippedLocal, hex: ann.redactColorHex)
            case .pixelate:
                let block = effectivePixelBlock(chosen: chosenPixelBlock(ann), rectHeight: Int(clippedLocal.height))
                next = pixelateRegion(current, rect: clippedLocal, block: block)
            case .gaussian:
                let radius = ann.blurRadiusPx >= 8 ? ann.blurRadiusPx * 0.85 : CGFloat(ann.strength * 8 + 4)
                next = gaussianRegion(current, rect: clippedLocal, radius: radius)
            }
            // Si un modo de privacidad no puede aplicarse, no se devuelve la
            // imagen sin tapar: se falla para que no se copie ni se guarde.
            guard let applied = next else { return nil }
            current = applied
        }

        return current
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
        guard let encoded = encodePngData(img) else {
            throw NSError(domain: "CaptureUltra", code: 2, userInfo: [NSLocalizedDescriptionKey: "PNG encoding failed"])
        }
        let pngData = stripPngMetadata(encoded)
        try FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
        try pngData.write(to: url, options: .atomic)
    }

    /// Codifica con ImageIO sin propiedades: NSBitmapImageRep anade un bloque eXIf.
    static func encodePngData(_ img: CGImage) -> Data? {
        let out = NSMutableData()
        guard let dest = CGImageDestinationCreateWithData(out as CFMutableData, "public.png" as CFString, 1, nil) else {
            return nil
        }
        CGImageDestinationAddImage(dest, img, nil)
        guard CGImageDestinationFinalize(dest) else { return nil }
        return out as Data
    }

    /// Quita del PNG los bloques de metadatos (EXIF, texto, fecha). Solo conserva
    /// los bloques de imagen y de color; borrar un bloque entero no rompe los CRC.
    static func stripPngMetadata(_ data: Data) -> Data {
        let signature: [UInt8] = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]
        let bytes = [UInt8](data)
        guard bytes.count >= 8, Array(bytes[0..<8]) == signature else { return data }
        let keep: Set<String> = ["IHDR", "PLTE", "IDAT", "IEND", "tRNS", "sRGB", "gAMA", "cHRM", "iCCP", "sBIT", "pHYs"]
        var out = signature
        var pos = 8
        while pos + 12 <= bytes.count {
            let len = Int(bytes[pos]) << 24 | Int(bytes[pos + 1]) << 16 | Int(bytes[pos + 2]) << 8 | Int(bytes[pos + 3])
            let end = pos + 12 + len
            guard len >= 0, end <= bytes.count else { return data }
            let type = String(bytes: bytes[(pos + 4)..<(pos + 8)], encoding: .ascii) ?? ""
            if keep.contains(type) { out.append(contentsOf: bytes[pos..<end]) }
            pos = end
            if type == "IEND" { break }
        }
        return Data(out)
    }

    static func copyToClipboard(image: CGImage) {
        let nsImage = NSImage(cgImage: image, size: NSSize(width: image.width, height: image.height))
        let pb = NSPasteboard.general
        pb.clearContents()
        pb.writeObjects([nsImage])
    }
}
