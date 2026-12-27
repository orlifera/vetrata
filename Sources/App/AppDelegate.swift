import AppKit
import SwiftUI

@MainActor final class AppDelegate: NSObject, NSApplicationDelegate {
    private var item: NSStatusItem?
    private let popover = NSPopover()

    func applicationDidFinishLaunching(_ n: Notification) {
        if customData == nil, let id = Bundle.main.bundleIdentifier, NSRunningApplication.runningApplications(withBundleIdentifier: id).contains(where: { $0 != .current }) { NSApp.terminate(nil); return }
        #if DEBUG
        if let p = ProcessInfo.processInfo.environment["VETRATA_SNAPSHOT"], customData != nil { Snapshot.take(to: p); return }
        if let p = ProcessInfo.processInfo.environment["VETRATA_BOARD"], let i = ProcessInfo.processInfo.environment["VETRATA_PICTURE"], customData != nil { Snapshot.board(to: p, over: i); return }
        #endif
        Switcher.shared.start()
        let i = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength); i.button?.target = self; i.button?.action = #selector(toggle); item = i; icon()
        store.onChange.append { [weak self] in self?.icon() }
        popover.behavior = .transient; popover.contentViewController = NSHostingController(rootView: PanelView())
        #if DEBUG
        if let p = ProcessInfo.processInfo.environment["VETRATA_REPORT"] { DispatchQueue.main.asyncAfter(deadline: .now() + (Double(ProcessInfo.processInfo.environment["VETRATA_SECONDS"] ?? "") ?? 4)) { try? Switcher.shared.report.write(toFile: p, atomically: true, encoding: .utf8); exit(0) } }
        #endif
    }
    private func icon() { item?.button?.image = NSImage(systemSymbolName: store.state.on ? "rectangle.on.rectangle.fill" : "rectangle.on.rectangle", accessibilityDescription: store.state.on ? "Vetrata, on" : "Vetrata, off") }
    func applicationShouldHandleReopen(_ s: NSApplication, hasVisibleWindows: Bool) -> Bool { toggle(); return false }
    @objc private func toggle() {
        if popover.isShown { popover.performClose(nil) } else if let b = item?.button { NSApp.activate(); popover.show(relativeTo: b.bounds, of: b, preferredEdge: .minY) }
    }
}
