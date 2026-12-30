#if DEBUG
import AppKit
import ScreenCaptureKit
import SwiftUI

/// Draws the panel into a file without showing it, for the pictures in the README. Not part of release builds.
@MainActor enum Snapshot {
    static func take(to path: String) {
        if ProcessInfo.processInfo.environment["VETRATA_SWITCHER"] != nil { switcher(to: path); return }
        let v = NSHostingView(rootView: PanelView().background(Color(nsColor: .windowBackgroundColor))), w = NSWindow(contentRect: CGRect(origin: .zero, size: v.fittingSize), styleMask: .borderless, backing: .buffered, defer: false)
        w.contentView = v; Shot.save(w, to: path, fit: true)
    }

    /// The board alone, on a plain colour. Needs no permission.
    private static func switcher(to path: String) {
        let (g, made) = windows(); Switcher.shared.sample(g, made, in: CGSize(width: 1100, height: 760))
        let v = NSHostingView(rootView: SwitcherView(switcher: .shared).background(Color(nsColor: .windowBackgroundColor))); v.safeAreaRegions = []
        let w = NSWindow(contentRect: CGRect(origin: .zero, size: v.fittingSize), styleMask: .borderless, backing: .buffered, defer: false); w.contentView = v; Shot.save(w, to: path, fit: true)
    }
    /// Invented windows and their pictures.
    private static func windows() -> ([Group], [String: CGImage]) {
        var n: UInt32 = 0, made: [String: CGImage] = [:]
        func pane(_ app: String, _ title: String, _ look: Mock.Look, _ hue: Double) -> Pane {
            n += 1; let r = ImageRenderer(content: Mock(look: look, hue: hue)); r.scale = 2; made["w\(n)"] = r.cgImage; return Pane(window: n, pid: 0, app: app, title: title, document: nil)
        }
        let g = [Group(name: "bakery-site", panes: [pane("/System/Applications/TextEdit.app", "index.html", .code, 0.58), pane("/Applications/Safari.app", "Fresh bread daily", .page, 0.08), pane("/System/Applications/Utilities/Terminal.app", "~/bakery-site", .shell, 0.35)]),
                 Group(name: "tide-clock", panes: [pane("/System/Applications/TextEdit.app", "Tide.swift", .code, 0.85), pane("/System/Applications/Utilities/Terminal.app", "tide-clock", .shell, 0.5)]), Group(name: nil, panes: [pane("/Applications/Safari.app", "Holiday plans", .page, 0.3)])]
        return (g, made)
    }
    /// The board with sample windows, on top of a picture that hides the real desktop. Only these two windows are photographed.
    static func board(to path: String, over picture: String) {
        let s = NSScreen.main!, back = NSWindow(contentRect: s.frame, styleMask: .borderless, backing: .buffered, defer: false)
        back.level = .popUpMenu; let i = NSImageView(image: NSImage(contentsOfFile: picture)!); i.imageScaling = .scaleAxesIndependently; back.contentView = i; back.orderFrontRegardless()
        let (g, made) = windows()
        let p = Switcher.shared.sample(g, made, on: s)
        Task {
            try? await Task.sleep(for: .seconds(1.2))
            if let c = try? await SCShareableContent.excludingDesktopWindows(false, onScreenWindowsOnly: true), let d = c.displays.first(where: { $0.displayID == CGMainDisplayID() }) {
                let f = SCContentFilter(display: d, including: c.windows.filter { [back.windowNumber, p.windowNumber].contains(Int($0.windowID)) }), o = SCStreamConfiguration(); o.width = d.width * 2; o.height = d.height * 2; o.showsCursor = false; o.scalesToFit = true; o.captureResolution = .best
                if let i = try? await SCScreenshotManager.captureImage(contentFilter: f, configuration: o) { try? NSBitmapImageRep(cgImage: i).representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: path)) }
            }
            exit(0)
        }
    }
}

/// A drawing of a window.
private struct Mock: View {
    enum Look { case code, page, shell }
    let look: Look, hue: Double
    private func bar(_ w: Double, _ c: Color, _ h: Double = 9) -> some View { Capsule().fill(c).frame(width: w, height: h) }
    var body: some View {
        let dark = look != .page, tint = Color(hue: hue, saturation: 0.55, brightness: dark ? 0.9 : 0.8)
        VStack(alignment: .leading, spacing: 0) {
            HStack(spacing: 7) { ForEach([0.0, 0.12, 0.36], id: \.self) { Circle().fill(Color(hue: $0, saturation: 0.65, brightness: 0.95)).frame(width: 11) } }.padding(12)
            VStack(alignment: .leading, spacing: 13) {
                switch look {
                case .code: ForEach(0..<13) { i in HStack(spacing: 8) { bar(40 + Double(i * 37 % 60), tint); bar(70 + Double(i * 53 % 130), .white.opacity(0.35)) }.padding(.leading, Double([0, 1, 1, 2, 2, 1, 0, 0, 1, 2, 2, 1, 0][i]) * 24) }
                case .shell: ForEach(0..<8) { i in HStack(spacing: 8) { bar(12, tint); bar(60 + Double(i * 71 % 190), .white.opacity(0.4)) } }
                case .page: RoundedRectangle(cornerRadius: 10).fill(LinearGradient(colors: [tint, tint.opacity(0.4)], startPoint: .topLeading, endPoint: .bottomTrailing)).frame(height: 130); bar(230, .black.opacity(0.65), 16); ForEach(0..<4) { i in bar(380 - Double(i * 47 % 120), .black.opacity(0.22)) }
                }
            }.padding(.horizontal, 22)
            Spacer(minLength: 0)
        }.frame(width: 520, height: 325, alignment: .topLeading).background(dark ? Color(hue: hue, saturation: 0.35, brightness: 0.14) : Color(white: 0.97))
    }
}
#endif
