import Cocoa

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
