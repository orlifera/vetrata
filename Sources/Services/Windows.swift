import AppKit
import ScreenCaptureKit

/// Not in the public headers, but the only way to tell which Accessibility window is which on screen.
@_silgen_name("_AXUIElementGetWindow") private func windowNumber(_ e: AXUIElement, _ id: UnsafeMutablePointer<UInt32>) -> AXError

/// Lists windows, brings one to the front and takes their pictures.
@MainActor enum Windows {
    /// The folder or file each window shows, read ahead of time because some apps answer slowly.
    private static var documents: [UInt32: String] = [:]
    private static let slow = DispatchQueue(label: "app.vetrata.documents", qos: .utility)

    nonisolated private static func value(_ e: AXUIElement, _ key: String) -> CFTypeRef? { var v: CFTypeRef?; return AXUIElementCopyAttributeValue(e, key as CFString, &v) == .success ? v : nil }
    nonisolated private static func windows(of pid: pid_t) -> [(UInt32, AXUIElement)] {
        let a = AXUIElementCreateApplication(pid); AXUIElementSetMessagingTimeout(a, 0.5)
        return (value(a, kAXWindowsAttribute) as? [AXUIElement] ?? []).compactMap { w in var n: UInt32 = 0; return windowNumber(w, &n) == .success ? (n, w) : nil }
    }
    static func learn(_ apps: [pid_t]) {
        guard AXIsProcessTrusted() else { return }
        slow.async {
            var found: [UInt32: String] = [:]
            for p in apps { for (n, w) in windows(of: p) { if let d = value(w, kAXDocumentAttribute) as? String { found[n] = URL(string: d).flatMap { $0.isFileURL ? $0.standardizedFileURL.path : nil } ?? d } } }
            DispatchQueue.main.async { MainActor.assumeIsolated { documents.merge(found) { $1 } } }
        }
    }
    static var regular: [NSRunningApplication] { NSWorkspace.shared.runningApplications.filter { $0.activationPolicy == .regular && !$0.isTerminated } }

    /// Windows on the current Space from front to back, then the apps that have none here.
    static func list() -> [Pane] {
        let apps = Dictionary(regular.map { ($0.processIdentifier, $0) }) { a, _ in a }
        let raw = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] ?? []
        var out: [Pane] = raw.compactMap { w in
            guard w[kCGWindowLayer as String] as? Int == 0, (w[kCGWindowAlpha as String] as? Double ?? 1) > 0, let pid = w[kCGWindowOwnerPID as String] as? Int32, let a = apps[pid], let n = w[kCGWindowNumber as String] as? UInt32,
                  let b = (w[kCGWindowBounds as String] as? NSDictionary).flatMap({ CGRect(dictionaryRepresentation: $0) }), b.width >= 120, b.height >= 80 else { return nil }
            let name = a.localizedName ?? "", t = w[kCGWindowName as String] as? String ?? ""
            return Pane(window: n, pid: pid, app: name, title: t.isEmpty ? name : t, document: documents[n])
        }
        let seen = Set(out.map(\.pid)); documents = documents.filter { d in out.contains { $0.window == d.key } }
        for a in regular where !seen.contains(a.processIdentifier) { out.append(Pane(window: nil, pid: a.processIdentifier, app: a.localizedName ?? "", title: a.localizedName ?? "", document: nil)) }
        return out
    }
    static func focus(_ p: Pane) {
        guard let app = NSRunningApplication(processIdentifier: p.pid) else { return }
        guard let n = p.window else {
            // Like a click in the Dock: goes to its Space, or opens a window if it has none.
            if let u = app.bundleURL { NSWorkspace.shared.openApplication(at: u, configuration: .init()) } else { app.activate() }
            return
        }
        slow.async {
            let e = AXUIElementCreateApplication(p.pid); AXUIElementSetMessagingTimeout(e, 0.5)
            // The app first: raising a window of an app in the background only sorts it among that app's own windows.
            if AXUIElementSetAttributeValue(e, kAXFrontmostAttribute as CFString, kCFBooleanTrue) != .success { DispatchQueue.main.async { app.activate() } }
            guard let w = windows(of: p.pid).first(where: { $0.0 == n })?.1 else { return }
            AXUIElementSetAttributeValue(w, kAXMainAttribute as CFString, kCFBooleanTrue); AXUIElementPerformAction(w, kAXRaiseAction as CFString)
        }
    }
    static func picture(_ w: SCWindow, width: Double) async -> CGImage? {
        let c = SCStreamConfiguration(), k = min(1, width * 2 / max(1, w.frame.width)); c.width = max(1, Int(w.frame.width * k)); c.height = max(1, Int(w.frame.height * k)); c.showsCursor = false; c.ignoreShadowsSingleWindow = true
        return try? await SCScreenshotManager.captureImage(contentFilter: SCContentFilter(desktopIndependentWindow: w), configuration: c)
    }
}
