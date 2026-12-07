import Cocoa

if CommandLine.arguments.contains("--self-test") {
    _ = NSApplication.shared
    var reportPath: String?
    if let idx = CommandLine.arguments.firstIndex(of: "--self-test"), idx + 1 < CommandLine.arguments.count {
        reportPath = CommandLine.arguments[idx + 1]
    }
    exit(SelfTest.run(reportPath: reportPath))
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.run()
