import AppKit
import Observation
import ScreenCaptureKit
import SwiftUI

/// Takes over Cmd-Tab: listens for the keys, shows the board and goes to the chosen window.
@MainActor @Observable final class Switcher {
    static let shared = Switcher()
    private(set) var board = Board()
    var chosen: String?
    private(set) var pictures: [String: CGImage] = [:]
    private(set) var working = false
    @ObservationIgnored private(set) var open = false
    @ObservationIgnored private var panel: NSPanel?
    @ObservationIgnored private var tap: CFMachPort?
    @ObservationIgnored private var source: CFRunLoopSource?
    @ObservationIgnored private var camera: Task<Void, Never>?
    @ObservationIgnored private var projects: [Project] = []
    #if DEBUG
    /// Tests send marked keys. With a mark set, the keys of the person at the Mac are left alone.
    @ObservationIgnored let mark = ProcessInfo.processInfo.environment["VETRATA_MARK"].flatMap(Int64.init)
    #else
    @ObservationIgnored let mark: Int64? = nil
    #endif

    func start() {
        store.onChange.append { [weak self] in self?.refresh() }
        NSWorkspace.shared.notificationCenter.addObserver(forName: NSWorkspace.didActivateApplicationNotification, object: nil, queue: .main) { n in
            let p = (n.userInfo?[NSWorkspace.applicationUserInfoKey] as? NSRunningApplication)?.processIdentifier; MainActor.assumeIsolated { if let p { Windows.learn([p]) } }
        }
        // Permission can come and go at any time. A listener without it could hold up the keyboard, so it is removed at once.
        every(1) { [weak self] in self?.refresh() }
        refresh(); learn()
    }
    private func learn() { projects = Projects.find(in: store.state.parents); Windows.learn(Windows.regular.map(\.processIdentifier)) }
    private func refresh() {
        let want = store.state.on && AXIsProcessTrusted()
        if want, tap == nil { listen(); learn() } else if !want, tap != nil { silence() }
        if working != (tap != nil) { working = tap != nil }
    }
    private func silence() { if let tap { CGEvent.tapEnable(tap: tap, enable: false); CFMachPortInvalidate(tap) }; if let source { CFRunLoopRemoveSource(CFRunLoopGetMain(), source, .commonModes) }; tap = nil; source = nil; close() }
    private func listen() {
        let mask = CGEventMask(1 << CGEventType.keyDown.rawValue | 1 << CGEventType.keyUp.rawValue | 1 << CGEventType.flagsChanged.rawValue)
        tap = CGEvent.tapCreate(tap: .cgSessionEventTap, place: .headInsertEventTap, options: .defaultTap, eventsOfInterest: mask, callback: { _, type, event, _ in
            MainActor.assumeIsolated { Switcher.shared.key(type, event) } ? nil : Unmanaged.passUnretained(event)
        }, userInfo: nil)
        guard let tap else { return }
        source = CFMachPortCreateRunLoopSource(nil, tap, 0); CFRunLoopAddSource(CFRunLoopGetMain(), source, .commonModes); CGEvent.tapEnable(tap: tap, enable: true)
    }
    /// True keeps the key from everyone else.
    private func key(_ type: CGEventType, _ e: CGEvent) -> Bool {
        if type == .tapDisabledByTimeout || type == .tapDisabledByUserInput { if let tap { CGEvent.tapEnable(tap: tap, enable: true) }; return false }
        if let mark, e.getIntegerValueField(.eventSourceUserData) != mark { return false }
        let f = e.flags, kind: Keys.Kind = type == .keyDown ? .down : type == .keyUp ? .up : .flags
        let a = Keys.read(kind, code: Int(e.getIntegerValueField(.keyboardEventKeycode)), command: f.contains(.maskCommand), shift: f.contains(.maskShift), other: f.contains(.maskControl) || f.contains(.maskAlternate), open: open)
        switch a {
        case .pass: return false
        case .swallow: return true
        case .open(let back): open = true; DispatchQueue.main.async { self.begin(back) }; return true
        case .move(let m): DispatchQueue.main.async { self.chosen = self.board.moved(self.chosen, m) }; return true
        case .choose: DispatchQueue.main.async { self.choose() }; return kind != .flags
        case .cancel: DispatchQueue.main.async { self.close() }; return true
        }
    }
    private func begin(_ back: Bool) {
        let screen = NSScreen.screens.first { $0.frame.contains(NSEvent.mouseLocation) } ?? NSScreen.main ?? NSScreen.screens[0], panes = Windows.list()
        guard !panes.isEmpty else { open = false; return }
        board = Board(Projects.group(panes, projects), width: screen.visibleFrame.width * 0.9, height: screen.visibleFrame.height * 0.86)
        // The window used before this one, wherever it is on the board. A quick Cmd-Tab goes back and forth.
        chosen = back ? board.order.last?.id : (panes.count > 1 ? panes[1] : panes[0]).id
        let p = panel ?? Self.makePanel(); panel = p
        // A quick press switches without showing anything.
        camera = Task { [weak self] in
            try? await Task.sleep(for: .milliseconds(120)); guard !Task.isCancelled, let self, self.open else { return }
            self.show(p, on: screen); await self.film()
        }
    }
    private func show(_ p: NSPanel, on s: NSScreen) {
        let v = NSHostingView(rootView: SwitcherView(switcher: self)); v.safeAreaRegions = []; p.contentView = v; let z = v.fittingSize
        p.setFrame(CGRect(x: s.visibleFrame.midX - z.width / 2, y: s.visibleFrame.midY - z.height / 2, width: z.width, height: z.height), display: true); p.orderFrontRegardless()
    }
    /// One picture of every window, then the chosen one again and again, and the others in turn.
    private func film() async {
        guard CGPreflightScreenCaptureAccess(), let c = try? await SCShareableContent.excludingDesktopWindows(true, onScreenWindowsOnly: true) else { while !Task.isCancelled, stillHeld() { try? await Task.sleep(for: .milliseconds(150)) }; return }
        let all = Dictionary(c.windows.map { ("w\($0.windowID)", $0) }) { a, _ in a }, ids = board.order.map(\.id).filter { all[$0] != nil }, width = board.tile
        func shoot(_ id: String) async { if let w = all[id], let i = await Windows.picture(w, width: width), !Task.isCancelled, open { pictures[id] = i } }
        await withTaskGroup(of: Void.self) { g in for id in ids { g.addTask { await shoot(id) } } }
        var n = 0
        while !Task.isCancelled, stillHeld() {
            if let chosen { await shoot(chosen) }
            if !ids.isEmpty { await shoot(ids[n % ids.count]); n += 1 }
            try? await Task.sleep(for: .milliseconds(120))
        }
    }
    /// In case the release of the key was missed, for example while a password field was in use.
    private func stillHeld() -> Bool { if mark == nil, open, !CGEventSource.flagsState(.combinedSessionState).contains(.maskCommand) { choose(); return false }; return open }
    func choose(_ id: String? = nil) {
        guard open else { return }
        let p = board.order.first { $0.id == id ?? chosen }; close(); if let p { Windows.focus(p) }
    }
    func close() { open = false; camera?.cancel(); camera = nil; panel?.orderOut(nil); panel?.contentView = nil; pictures = [:]; learn() }

    private static func makePanel() -> NSPanel {
        let p = NSPanel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        p.isReleasedWhenClosed = false; p.level = .popUpMenu; p.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .transient, .ignoresCycle]; p.isOpaque = false; p.backgroundColor = .clear; p.hasShadow = false; p.hidesOnDeactivate = false; return p
    }
    #if DEBUG
    /// Shows made-up windows, for the pictures in the README.
    func sample(_ groups: [Group], _ made: [String: CGImage], in s: CGSize) { board = Board(groups, width: s.width, height: s.height); pictures = made; chosen = board.order[1].id }
    func sample(_ groups: [Group], _ made: [String: CGImage], on s: NSScreen) -> NSPanel {
        sample(groups, made, in: CGSize(width: s.visibleFrame.width * 0.8, height: s.visibleFrame.height * 0.8))
        let p = Self.makePanel(); show(p, on: s); return p
    }
    #endif
    var report: String { "listening \(working), open \(open), groups \(board.rows.joined().count), panes \(board.order.count), pictures \(pictures.count), tile \(Int(board.tile)), panel \(panel?.isVisible == true)" }
}
