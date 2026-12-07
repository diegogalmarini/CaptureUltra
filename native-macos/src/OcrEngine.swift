import Cocoa
import Vision

struct OcrLanguageInfo {
    let tag: String
    let name: String
}

struct OcrOutcome {
    let text: String
    let languageTag: String
    let languageName: String
    let autoDetected: Bool
}

enum OcrEngineLocal {
    static func availableLanguages() -> [OcrLanguageInfo] {
        return [
            OcrLanguageInfo(tag: "es-ES", name: "Español (España)"),
            OcrLanguageInfo(tag: "en-US", name: "English (US)"),
            OcrLanguageInfo(tag: "fr-FR", name: "Français"),
            OcrLanguageInfo(tag: "pt-BR", name: "Português"),
            OcrLanguageInfo(tag: "de-DE", name: "Deutsch"),
            OcrLanguageInfo(tag: "it-IT", name: "Italiano")
        ]
    }

    static func displayName(for tag: String) -> String {
        for info in availableLanguages() {
            if info.tag.caseInsensitiveCompare(tag) == .orderedSame {
                return info.name
            }
        }
        return Locale(identifier: "es").localizedString(forIdentifier: tag) ?? tag
    }

    private static func preprocessForOcr(_ source: CGImage) -> CGImage {
        let w = max(1, source.width)
        let h = max(1, source.height)
        let scale: CGFloat = (min(w, h) < 80) ? 2.5 : (max(w, h) <= 1400 ? 2.0 : 1.0)
        let pad: CGFloat = 20
        let outW = Int(round(CGFloat(w) * scale + pad * 2))
        let outH = Int(round(CGFloat(h) * scale + pad * 2))
        guard let cs = CGColorSpace(name: CGColorSpace.sRGB),
              let cg = CGContext(
                data: nil,
                width: outW,
                height: outH,
                bitsPerComponent: 8,
                bytesPerRow: outW * 4,
                space: cs,
                bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
              ) else {
            return source
        }
        // Sample top-left pixel as quiet border fill so edge characters never clip
        cg.setFillColor(NSColor.white.cgColor)
        let rep = NSBitmapImageRep(cgImage: source)
        if let c = rep.colorAt(x: 0, y: 0)?.usingColorSpace(.sRGB) {
            cg.setFillColor(c.cgColor)
        }
        cg.fill(CGRect(x: 0, y: 0, width: outW, height: outH))
        cg.interpolationQuality = .high
        cg.draw(source, in: CGRect(x: pad, y: pad, width: CGFloat(outW) - pad * 2, height: CGFloat(outH) - pad * 2))
        return cg.makeImage() ?? source
    }

    private static func detectLanguage(text: String) -> (tag: String, name: String) {
        let lower = text.lowercased()
        let spanishChars = CharacterSet(charactersIn: "áéíóúüñ¿¡")
        if lower.rangeOfCharacter(from: spanishChars) != nil {
            return ("es-ES", "Español (España)")
        }
        let spanishWords = [" el ", " la ", " los ", " las ", " de ", " para ", " con ", " que ", " una ", " por ", " pulsa ", " correo ", " factura ", " guardar ", " así "]
        let englishWords = [" the ", " and ", " for ", " with ", " your ", " click ", " save ", " account ", " billing ", " email ", " password ", " file "]
        let padded = " " + lower + " "
        var esHits = 0
        var enHits = 0
        for w in spanishWords where padded.contains(w) { esHits += 1 }
        for w in englishWords where padded.contains(w) { enHits += 1 }
        if enHits > esHits {
            return ("en-US", "English (US)")
        }
        return ("es-ES", "Español (España)")
    }

    private static func runVision(_ image: CGImage, languages: [String], cpuOnly: Bool) -> [String] {
        var linesOut: [String] = []
        let req = VNRecognizeTextRequest { request, _ in
            guard let observations = request.results as? [VNRecognizedTextObservation] else { return }
            let sorted = observations.sorted { a, b in
                if abs(a.boundingBox.midY - b.boundingBox.midY) > 0.015 {
                    return a.boundingBox.midY > b.boundingBox.midY
                }
                return a.boundingBox.minX < b.boundingBox.minX
            }
            for obs in sorted {
                if let top = obs.topCandidates(1).first {
                    let s = top.string.trimmingCharacters(in: .whitespacesAndNewlines)
                    if !s.isEmpty { linesOut.append(s) }
                }
            }
        }
        req.recognitionLevel = .accurate
        req.usesLanguageCorrection = true
        req.usesCPUOnly = cpuOnly
        req.recognitionLanguages = languages

        let handler = VNImageRequestHandler(cgImage: image, options: [:])
        do {
            try handler.perform([req])
        } catch {
            return []
        }
        return linesOut
    }

    static func transcribe(_ image: CGImage, languageTag: String) -> OcrOutcome {
        let prepared = preprocessForOcr(image)
        let autoMode = languageTag.isEmpty || languageTag.caseInsensitiveCompare("auto") == .orderedSame
        let langs = autoMode
            ? ["es-ES", "en-US", "fr-FR", "pt-BR", "de-DE", "it-IT"]
            : [languageTag]
        let isCi = ProcessInfo.processInfo.environment["GITHUB_ACTIONS"] != nil

        var linesOut: [String]
        if isCi {
            linesOut = runVision(prepared, languages: langs, cpuOnly: true)
        } else {
            linesOut = runVision(prepared, languages: langs, cpuOnly: false)
            if linesOut.isEmpty {
                linesOut = runVision(prepared, languages: langs, cpuOnly: true)
            }
        }

        let text = linesOut.joined(separator: "\n").trimmingCharacters(in: .whitespacesAndNewlines)
        if autoMode {
            let det = detectLanguage(text: text)
            return OcrOutcome(text: text, languageTag: det.tag, languageName: det.name, autoDetected: true)
        }
        return OcrOutcome(text: text, languageTag: languageTag, languageName: displayName(for: languageTag), autoDetected: false)
    }
}
