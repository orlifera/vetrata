import AppKit
import SwiftUI

/// The panel under the menu bar icon. A popover hangs from the icon, so it opens above the screen's edge when the menu bar
/// hides itself, and grows upwards. This one always starts below the bar and grows down.
@MainActor final class Dropdown: NSObject, NSWindowDelegate {
    private final class Panel: NSPanel {
        override var canBecomeKey: Bool { true }
        override func cancelOperation(_ sender: Any?) { close() }
    }
    private let panel = Panel(contentRect: CGRect(x: 0, y: 0, width: 330, height: 200), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: true)
    private var middle: CGFloat = 0, area = CGRect.zero, size = CGSize(width: 330, height: 200), closed = Date.distantPast, watch: Any?
    var isShown: Bool { panel.isVisible }

    init(_ content: some View) {
        super.init()
        panel.isOpaque = false; panel.backgroundColor = .clear; panel.hasShadow = true; panel.level = .popUpMenu; panel.isReleasedWhenClosed = false; panel.animationBehavior = .utilityWindow
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]; panel.delegate = self
        let back = NSVisualEffectView(); back.material = .popover; back.state = .active
        let r: CGFloat = 16, mask = NSImage(size: CGSize(width: 2 * r + 1, height: 2 * r + 1), flipped: false) { NSColor.black.setFill(); NSBezierPath(roundedRect: $0, xRadius: r, yRadius: r).fill(); return true }
        mask.capInsets = NSEdgeInsets(top: r, left: r, bottom: r, right: r); mask.resizingMode = .stretch; back.maskImage = mask
        let host = NSHostingView(rootView: ScrollView { content.onGeometryChange(for: CGSize.self) { $0.size } action: { [weak self] s in self?.fit(s) }.fixedSize() }.scrollBounceBehavior(.basedOnSize).ignoresSafeArea())
        host.sizingOptions = []; host.autoresizingMask = [.width, .height]; back.addSubview(host); panel.contentView = back; host.frame = back.bounds
    }
    func toggle(from button: NSStatusBarButton?) {
        if isShown { panel.close(); return }
        if Date.now.timeIntervalSince(closed) < 0.25 { return } // this click on the icon has just closed it
        guard let screen = button?.window?.screen ?? NSScreen.main else { return }
        area = screen.visibleFrame
        // Even if the menu bar takes no room now, it comes down over the top edge.
        area.size.height = min(area.maxY, screen.frame.maxY - max(screen.safeAreaInsets.top, NSStatusBar.system.thickness)) - area.minY
        middle = button?.window?.frame.midX ?? area.maxX; place(); panel.orderFrontRegardless(); panel.makeKey() // without activating the app, so that closing it does not move the focus
        watch = NSEvent.addGlobalMonitorForEvents(matching: [.leftMouseDown, .rightMouseDown]) { [weak self] _ in MainActor.assumeIsolated { self?.panel.close() } }
    }
    private func fit(_ s: CGSize) { guard s.width > 1, s.height > 1, s != size else { return }; size = s; if area != .zero { place() } }
    private func place() { panel.setFrame(Self.frame(size, middle: middle, in: area), display: true); panel.invalidateShadow() }
    /// Below the bar, centred on the icon, and always whole on the screen.
    nonisolated static func frame(_ s: CGSize, middle: CGFloat, in area: CGRect) -> CGRect {
        let h = min(s.height, area.height - 16), x = max(area.minX + 8, min(middle - s.width / 2, area.maxX - s.width - 8))
        return CGRect(x: x.rounded(), y: (area.maxY - 6 - h).rounded(), width: s.width, height: h)
    }
    func windowDidResignKey(_ n: Notification) { panel.close() }
    func windowWillClose(_ n: Notification) { closed = .now; if let watch { NSEvent.removeMonitor(watch) }; watch = nil }
}
