import Cocoa
import ImageIO

enum SelfTest {
    private static func meanEdgeEnergy(cg: CGImage, roi: CGRect) -> Double {
        let rep = NSBitmapImageRep(cgImage: cg)
        let w = cg.width
        let h = cg.height
        let x0 = max(0, Int(roi.minX))
        let y0 = max(0, Int(roi.minY))
        let x1 = min(w - 2, Int(roi.maxX))
        let y1 = min(h - 2, Int(roi.maxY))
        guard x1 > x0, y1 > y0, let data = rep.bitmapData else { return 0 }
        let bpr = rep.bytesPerRow
        let spp = max(3, rep.samplesPerPixel)
        var sum: Double = 0
        var count: Int = 0
        for y in y0..<y1 {
            let row = y * bpr
            let nextRow = (y + 1) * bpr
            for x in x0..<x1 {
                let p = row + x * spp
                let px = row + (x + 1) * spp
                let py = nextRow + x * spp
                let l0 = Int(data[p]) * 299 + Int(data[p + 1]) * 587 + Int(data[p + 2]) * 114
                let lx = Int(data[px]) * 299 + Int(data[px + 1]) * 587 + Int(data[px + 2]) * 114
                let ly = Int(data[py]) * 299 + Int(data[py + 1]) * 587 + Int(data[py + 2]) * 114
                sum += Double(abs(l0 - lx) + abs(l0 - ly)) / 1000.0
                count += 1
            }
        }
        return count > 0 ? sum / Double(count) : 0
    }

    private static func renderSyntheticTextBitmap(lines: [String]) -> CGImage? {
        let w = 820
        let h = 220
        guard let cs = CGColorSpace(name: CGColorSpace.sRGB),
              let cg = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                                 space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return nil }
        cg.setFillColor(NSColor.white.cgColor)
        cg.fill(CGRect(x: 0, y: 0, width: w, height: h))
        cg.saveGState()
        cg.translateBy(x: 0, y: CGFloat(h))
        cg.scaleBy(x: 1, y: -1)
        NSGraphicsContext.saveGraphicsState()
        NSGraphicsContext.current = NSGraphicsContext(cgContext: cg, flipped: true)
        let attrs: [NSAttributedString.Key: Any] = [
            .font: NSFont.boldSystemFont(ofSize: 24),
            .foregroundColor: NSColor.black
        ]
        var y: CGFloat = 34
        for line in lines {
            (line as NSString).draw(at: NSPoint(x: 34, y: y), withAttributes: attrs)
            y += 46
        }
        NSGraphicsContext.restoreGraphicsState()
        cg.restoreGState()
        return cg.makeImage()
    }

    private static func assertTrue(_ cond: Bool, _ msg: String) throws {
        if !cond { throw NSError(domain: "SelfTest", code: 1, userInfo: [NSLocalizedDescriptionKey: "ASSERT FAILED: \(msg)"]) }
    }

    /// Píxeles RGBA8 (sRGB, de arriba abajo) de una imagen.
    private static func readRGBA(_ img: CGImage) -> [UInt8] {
        let w = img.width, h = img.height
        var buf = [UInt8](repeating: 0, count: w * h * 4)
        guard let cs = CGColorSpace(name: CGColorSpace.sRGB) else { return buf }
        buf.withUnsafeMutableBytes { ptr in
            if let ctx = CGContext(data: ptr.baseAddress, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                                   space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) {
                ctx.interpolationQuality = .none
                ctx.draw(img, in: CGRect(x: 0, y: 0, width: w, height: h))
            }
        }
        return buf
    }

    /// Tipos de chunk de un PNG (IHDR, IDAT, tEXt...).
    private static func pngChunkTypes(_ data: Data) -> [String] {
        let bytes = [UInt8](data)
        var types: [String] = []
        var pos = 8
        while pos + 8 <= bytes.count {
            let len = Int(bytes[pos]) << 24 | Int(bytes[pos + 1]) << 16 | Int(bytes[pos + 2]) << 8 | Int(bytes[pos + 3])
            let type = String(bytes: bytes[(pos + 4)..<(pos + 8)], encoding: .ascii) ?? "????"
            types.append(type)
            pos += 12 + len
            if type == "IEND" { break }
        }
        return types
    }

    /// 8-12. Modos de privacidad: Redact sólido, pixelado por media real,
    /// PNG aplanado sin metadatos, OCR sobre la imagen aplanada y config.
    private static func runPrivacyModeTests(sample: CGImage, logLines: inout [String]) throws {
        let fullCrop = CGRect(x: 0, y: 0, width: sample.width, height: sample.height)
        let area = CGRect(x: 24, y: 118, width: 700, height: 46)
        let w = sample.width
        let srcPx = readRGBA(sample)
        var ink = 0
        for y in Int(area.minY)..<Int(area.maxY) {
            for x in Int(area.minX)..<Int(area.maxX) where srcPx[(y * w + x) * 4] < 200 { ink += 1 }
        }
        try assertTrue(ink > 300, "El texto de prueba debe pintar el area a tapar")

        // 8. Redact: todos los pixeles del area son el color solido opaco
        for hex in [AppConfig.redactBlackHex, AppConfig.redactDarkGrayHex, "#80FF0000"] {
            let ann = AnnotationItem(kind: .blur)
            ann.blurMode = .redact
            ann.redactColorHex = hex
            ann.bounds = area
            guard let flat = Renderer.applyBlursToCrop(baseImage: sample, crop: fullCrop, annotations: [ann]),
                  let rendered = Renderer.renderAnnotated(baseImage: sample, crop: fullCrop, annotations: [ann]) else {
                throw NSError(domain: "SelfTest", code: 8, userInfo: [NSLocalizedDescriptionKey: "Redact render failed"])
            }
            let c = Renderer.parseRedactColor(hex)
            for img in [flat, rendered] {
                let px = readRGBA(img)
                var bad = 0
                for y in Int(area.minY)..<Int(area.maxY) {
                    for x in Int(area.minX)..<Int(area.maxX) {
                        let p = (y * w + x) * 4
                        if px[p] != c.r || px[p + 1] != c.g || px[p + 2] != c.b || px[p + 3] != 255 { bad += 1 }
                    }
                }
                try assertTrue(bad == 0, "Redact \(hex): \(bad) pixeles distintos del color solido")
                try assertTrue(px[0] == srcPx[0] && px[3] == srcPx[3], "Redact no debe tocar fuera del area")
            }
        }
        logLines.append("8. macOS Redact (negro, gris oscuro, alfa forzado a opaco): todos los pixeles del area = color solido OK")

        // 9. Pixelado: bloques uniformes e iguales a la media real
        for (i, pa) in [area, CGRect(x: 24, y: 110, width: 700, height: 66)].enumerated() {
            let ann = AnnotationItem(kind: .blur)
            ann.blurMode = .pixelate
            ann.blurRadiusPx = 18
            ann.bounds = pa
            let block = Renderer.effectivePixelBlock(chosen: Renderer.chosenPixelBlock(ann), rectHeight: Int(pa.height))
            try assertTrue(block >= Int((Double(pa.height) / 3.0).rounded(.up)), "Bloque minimo = alto/3")
            guard let flat = Renderer.applyBlursToCrop(baseImage: sample, crop: fullCrop, annotations: [ann]) else {
                throw NSError(domain: "SelfTest", code: 9, userInfo: [NSLocalizedDescriptionKey: "Pixelate failed"])
            }
            let px = readRGBA(flat)
            var blocks = 0
            var by = Int(pa.minY)
            while by < Int(pa.maxY) {
                let bh = min(block, Int(pa.maxY) - by)
                var bx = Int(pa.minX)
                while bx < Int(pa.maxX) {
                    let bw = min(block, Int(pa.maxX) - bx)
                    let f = (by * w + bx) * 4
                    var sums = [0, 0, 0]
                    for y in by..<(by + bh) {
                        for x in bx..<(bx + bw) {
                            let p = (y * w + x) * 4
                            try assertTrue(px[p] == px[f] && px[p + 1] == px[f + 1] && px[p + 2] == px[f + 2],
                                           "Bloque no uniforme en (\(bx),\(by))")
                            sums[0] += Int(srcPx[p]); sums[1] += Int(srcPx[p + 1]); sums[2] += Int(srcPx[p + 2])
                        }
                    }
                    let n = bw * bh
                    for k in 0..<3 {
                        let mean = (sums[k] + n / 2) / n
                        try assertTrue(abs(Int(px[f + k]) - mean) <= 1, "El bloque debe ser la media real")
                    }
                    blocks += 1
                    bx += block
                }
                by += block
            }
            logLines.append("9\(i == 0 ? "a" : "b"). macOS Pixelado \(Int(pa.width))x\(Int(pa.height)): bloque=\(block)px, bloques=\(blocks), uniformes y = media real OK")
        }

        // 10. PNG exportado aplanado y sin metadatos de texto, EXIF ni fecha
        let redAnn = AnnotationItem(kind: .blur)
        redAnn.blurMode = .redact
        redAnn.bounds = area
        let tmpPng = URL(fileURLWithPath: NSTemporaryDirectory()).appendingPathComponent("captureultra_redact_\(UUID().uuidString).png")
        defer { try? FileManager.default.removeItem(at: tmpPng) }
        try Renderer.exportPng(baseImage: sample, crop: fullCrop, annotations: [redAnn], to: tmpPng)
        let data = try Data(contentsOf: tmpPng)
        let chunks = pngChunkTypes(data)
        for bad in ["tEXt", "iTXt", "zTXt", "eXIf", "tIME"] {
            try assertTrue(!chunks.contains(bad), "El PNG exportado no debe llevar \(bad): \(chunks)")
        }
        if let src = CGImageSourceCreateWithData(data as CFData, nil),
           let loaded = CGImageSourceCreateImageAtIndex(src, 0, nil) {
            let px = readRGBA(loaded)
            var bad = 0
            for y in Int(area.minY)..<Int(area.maxY) {
                for x in Int(area.minX)..<Int(area.maxX) {
                    let p = (y * w + x) * 4
                    if px[p] > 2 || px[p + 1] > 2 || px[p + 2] > 2 { bad += 1 }
                }
            }
            try assertTrue(bad == 0, "El PNG guardado debe llevar el area tapada")
        }
        logLines.append("10. macOS PNG aplanado; chunks=\(chunks.joined(separator: ",")) (sin texto, EXIF ni fecha) OK")

        // 11. OCR sobre la imagen aplanada: no recupera el secreto
        for mode in [BlurKind.redact, BlurKind.pixelate] {
            let ann = AnnotationItem(kind: .blur)
            ann.blurMode = mode
            ann.blurRadiusPx = 18
            ann.bounds = area
            guard let flat = Renderer.applyBlursToCrop(baseImage: sample, crop: fullCrop, annotations: [ann]) else {
                throw NSError(domain: "SelfTest", code: 11, userInfo: [NSLocalizedDescriptionKey: "Flatten failed"])
            }
            let res = OcrEngineLocal.transcribe(flat, languageTag: "auto")
            let low = res.text.lowercased().replacingOccurrences(of: " ", with: "")
            try assertTrue(!low.contains("sk_live") && !low.contains("123456"), "OCR no debe leer el secreto tapado: \(res.text)")
            try assertTrue(low.contains("factura"), "OCR debe seguir leyendo el texto no tapado")
        }
        logLines.append("11. macOS OCR sobre imagen aplanada: con Redact y Pixelado no lee el secreto OK")

        // 12. Config: pixelado por defecto, migracion 1.2.0 y eleccion respetada
        try assertTrue(AppConfig().resolvedBlurMode() == .pixelate, "El modo por defecto debe ser pixelado")
        func cfgData(_ mode: String, userSet: Bool?, redact: String? = nil) throws -> Data {
            let base = try JSONEncoder().encode(AppConfig())
            var dict = (try JSONSerialization.jsonObject(with: base) as? [String: Any]) ?? [:]
            dict["defaultBlurMode"] = mode
            dict.removeValue(forKey: "blurModeUserSet")
            dict.removeValue(forKey: "redactColor")
            if let u = userSet { dict["blurModeUserSet"] = u }
            if let r = redact { dict["redactColor"] = r }
            return try JSONSerialization.data(withJSONObject: dict)
        }
        try assertTrue(AppConfig.decode(from: try cfgData("gaussian", userSet: nil))?.resolvedBlurMode() == .pixelate,
                       "Config 1.2.0 con gaussian implicito pasa a pixelado")
        let kept = AppConfig.decode(from: try cfgData("pixelate", userSet: nil))
        try assertTrue(kept?.resolvedBlurMode() == .pixelate && kept?.blurModeUserSet == true, "Config con pixelate se respeta")
        try assertTrue(AppConfig.decode(from: try cfgData("gaussian", userSet: true))?.resolvedBlurMode() == .gaussian,
                       "Eleccion explicita de gaussian se respeta")
        let rc = AppConfig.decode(from: try cfgData("redact", userSet: nil, redact: "dark_gray"))
        try assertTrue(rc?.resolvedBlurMode() == .redact && rc?.resolvedRedactColorHex() == AppConfig.redactDarkGrayHex,
                       "Config redact + gris oscuro")
        logLines.append("12. macOS Config: pixelado por defecto, migracion 1.2.0 y eleccion respetada OK")
    }

    static func run(reportPath: String?) -> Int32 {
        var logLines: [String] = []
        do {
            // 1. Render synthetic Spanish sample & test Gaussian/Pixelate blur + vectors + Vision OCR
            guard let sample = renderSyntheticTextBitmap(lines: [
                "CaptureUltra — Capturas locales",
                "Factura privada: 48920 EUR",
                "Token secreto: sk_live_demo_123456"
            ]) else {
                throw NSError(domain: "SelfTest", code: 2, userInfo: [NSLocalizedDescriptionKey: "Failed to build test bitmap"])
            }

            let fullCrop = CGRect(x: 0, y: 0, width: sample.width, height: sample.height)
            let blurRect = CGRect(x: 24, y: 118, width: 700, height: 60)

            let gAnn = AnnotationItem(kind: .blur)
            gAnn.blurMode = .gaussian
            gAnn.strength = 3
            gAnn.blurRadiusPx = 24
            gAnn.bounds = blurRect

            let rectAnn = AnnotationItem(kind: .rect)
            rectAnn.bounds = CGRect(x: 28, y: 74, width: 420, height: 40)
            rectAnn.colorHex = "#EF4444"
            rectAnn.strokeWidthPx = 5

            guard let renderedGauss = Renderer.renderAnnotated(baseImage: sample, crop: fullCrop, annotations: [gAnn, rectAnn]) else {
                throw NSError(domain: "SelfTest", code: 3, userInfo: [NSLocalizedDescriptionKey: "Render failed"])
            }

            let eBefore = meanEdgeEnergy(cg: sample, roi: blurRect)
            let eGauss = meanEdgeEnergy(cg: renderedGauss, roi: blurRect)
            let redGauss = (1.0 - (eGauss / max(0.001, eBefore))) * 100.0
            logLines.append(String(format: "1. macOS Gaussian blur reduction=%.1f%%", redGauss))
            try assertTrue(redGauss > 75.0, "Gaussian blur must reduce >75% edge energy")

            let pAnn = AnnotationItem(kind: .blur)
            pAnn.blurMode = .pixelate
            pAnn.strength = 2
            pAnn.blurRadiusPx = 18
            pAnn.bounds = blurRect
            guard let renderedPix = Renderer.applyBlursToCrop(baseImage: sample, crop: fullCrop, annotations: [pAnn]) else {
                throw NSError(domain: "SelfTest", code: 4, userInfo: [NSLocalizedDescriptionKey: "Pixelate failed"])
            }
            let ePix = meanEdgeEnergy(cg: renderedPix, roi: blurRect)
            let redPix = (1.0 - (ePix / max(0.001, eBefore))) * 100.0
            logLines.append(String(format: "2. macOS Pixelate reduction=%.1f%%", redPix))
            try assertTrue(redPix > 55.0, "Pixelate must reduce >55% edge energy")

            // 3. Annotation move / snapshot / restore
            let mv = AnnotationItem(kind: .rect)
            mv.bounds = CGRect(x: 40, y: 50, width: 100, height: 60)
            let snap = mv.snapshotGeometry()
            mv.translate(dx: 20, dy: -10)
            try assertTrue(mv.bounds.origin.x == 60 && mv.bounds.origin.y == 40, "Translate rect")
            mv.restoreGeometry(snap)
            try assertTrue(mv.bounds.origin.x == 40 && mv.bounds.origin.y == 50, "Restore rect")
            logLines.append("3. Annotation translate/snapshot/restore: OK")

            // 4. Apple Vision OCR upright check
            let ocrRes = OcrEngineLocal.transcribe(sample, languageTag: "auto")
            logLines.append("4. Vision OCR: lang=\(ocrRes.languageTag), text=\(ocrRes.text.replacingOccurrences(of: "\n", with: " | "))")
            try assertTrue(ocrRes.text.lowercased().contains("factura"), "Vision OCR should read 'factura'")

            // 5. Export PNG roundtrip
            let tmpPng = URL(fileURLWithPath: NSTemporaryDirectory()).appendingPathComponent("captureultra_macos_selftest.png")
            try Renderer.exportPng(baseImage: sample, crop: fullCrop, annotations: [gAnn, rectAnn], to: tmpPng)
            try assertTrue(FileManager.default.fileExists(atPath: tmpPng.path), "PNG exported")
            try? FileManager.default.removeItem(at: tmpPng)
            logLines.append("5. Export PNG: OK")
            try OverlayCoordinator.verifyToolbarLayout()
            logLines.append("6. macOS Liquid Glass & vertical toolbar order: OK")
            for lc in I18n.supportedCodes {
                I18n.setLanguage(lc)
                try assertTrue(I18n.currentLang == lc, "I18n.currentLang mismatch: \(lc)")
                try assertTrue(!I18n.t("menu_new_capture").isEmpty, "Missing menu_new_capture in \(lc)")
                try assertTrue(!I18n.t("ocr_win_title").isEmpty, "Missing ocr_win_title in \(lc)")
            }
            I18n.setLanguage("auto")
            logLines.append("7. 6-language I18n (en/es/it/fr/de/pt): OK")
            try runPrivacyModeTests(sample: sample, logLines: &logLines)
            logLines.append("ALL_SELFTESTS_PASSED")

            let out = logLines.joined(separator: "\n") + "\n"
            print(out)
            if let rp = reportPath, !rp.isEmpty {
                try out.write(toFile: rp, atomically: true, encoding: .utf8)
            }
            return 0
        } catch {
            logLines.append("ERROR: \(error)")
            let out = logLines.joined(separator: "\n") + "\n"
            fputs(out, stderr)
            if let rp = reportPath, !rp.isEmpty {
                try? out.write(toFile: rp, atomically: true, encoding: .utf8)
            }
            return 1
        }
    }
}
