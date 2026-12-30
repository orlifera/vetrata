import Foundation

/// A window, or an app that has none on this Space (`window` is nil).
struct Pane: Identifiable, Equatable {
    var window: UInt32?
    var pid: Int32
    var app: String
    var title: String
    var document: String?
    var id: String { window.map { "w\($0)" } ?? "p\(pid)" }
}
struct Project: Equatable { var name, path: String }
struct Group: Equatable {
    var name: String?
    var panes: [Pane]
}

enum Projects {
    static func find(in parents: [String]) -> [Project] {
        parents.flatMap { p in
            ((try? FileManager.default.contentsOfDirectory(at: URL(fileURLWithPath: p), includingPropertiesForKeys: [.isDirectoryKey], options: .skipsHiddenFiles)) ?? [])
                .filter { (try? $0.resourceValues(forKeys: [.isDirectoryKey]))?.isDirectory == true }.map { Project(name: $0.lastPathComponent, path: p + "/" + $0.lastPathComponent) }
        }.sorted { ($0.name.count, $1.name) > ($1.name.count, $0.name) } // the longest name first, so "shop-api" wins over "shop"
    }
    /// The folder of the window's document decides. Without one, the project's name as a word of its own in the title.
    static func of(_ p: Pane, among all: [Project]) -> Project? {
        if let d = p.document, let hit = all.first(where: { d == $0.path || d.hasPrefix($0.path + "/") }) { return hit }
        return all.first { $0.name.count > 2 && names($0.name, in: p.title) }
    }
    static func names(_ word: String, in text: String) -> Bool {
        var from = text.startIndex
        func part(_ c: Character) -> Bool { c.isLetter || c.isNumber || c == "-" || c == "_" }
        while let r = text.range(of: word, options: [.caseInsensitive, .diacriticInsensitive], range: from..<text.endIndex) {
            if (r.lowerBound == text.startIndex || !part(text[text.index(before: r.lowerBound)])) && (r.upperBound == text.endIndex || !part(text[r.upperBound])) { return true }
            from = text.index(after: r.lowerBound)
        }
        return false
    }
    /// `panes` come front to back. Projects keep that order; windows without a project come last.
    static func group(_ panes: [Pane], _ all: [Project]) -> [Group] {
        var out: [Group] = [], rest: [Pane] = []
        for p in panes {
            guard let n = of(p, among: all)?.name else { rest.append(p); continue }
            if let i = out.firstIndex(where: { $0.name == n }) { out[i].panes.append(p) } else { out.append(Group(name: n, panes: [p])) }
        }
        return rest.isEmpty ? out : out + [Group(name: nil, panes: rest)]
    }
}

/// Places the groups in rows, with previews as large as the screen allows.
struct Board: Equatable {
    struct Segment: Equatable { var name: String?; var panes: [Pane] }
    var rows: [[Segment]] = [], tile = 280.0
    static let gap = 14.0, header = 30.0, caption = 34.0
    init() {}
    init(_ groups: [Group], width: Double, height: Double) {
        for t in [320.0, 280, 240, 200, 160, 130] {
            tile = t; rows = Self.place(groups, columns: max(1, Int((width - Self.gap) / (t + 2 * Self.gap))))
            if Double(rows.count) * Self.rowHeight(t) <= height { return }
        }
    }
    static func rowHeight(_ t: Double) -> Double { t * 0.625 + caption + header + 3 * gap }
    static func place(_ groups: [Group], columns: Int) -> [[Segment]] {
        var rows: [[Segment]] = [], used = 0
        for g in groups {
            var left = ArraySlice(g.panes)
            if used + left.count > columns || rows.isEmpty { rows.append([]); used = 0 }
            while !left.isEmpty {
                if used == columns { rows.append([]); used = 0 }
                let n = min(columns - used, left.count); rows[rows.count - 1].append(Segment(name: g.name, panes: Array(left.prefix(n)))); used += n; left = left.dropFirst(n)
            }
        }
        return rows
    }
    var order: [Pane] { rows.flatMap { $0.flatMap(\.panes) } }
    enum Move { case next, previous, up, down }
    func moved(_ id: String?, _ m: Move) -> String? {
        let all = order; guard let i = all.firstIndex(where: { $0.id == id }) else { return all.first?.id }
        switch m {
        case .next: return all[(i + 1) % all.count].id
        case .previous: return all[(i + all.count - 1) % all.count].id
        case .up, .down:
            let lines = rows.map { $0.flatMap(\.panes) }, r = lines.firstIndex { $0.contains { $0.id == id } }!, c = lines[r].firstIndex { $0.id == id }!
            let to = lines[(r + (m == .down ? 1 : lines.count - 1)) % lines.count]; return to[min(c, to.count - 1)].id
        }
    }
}

/// What a key means. Everything it does not know is passed on.
enum Keys {
    enum Action: Equatable { case pass, swallow, open(back: Bool), move(Board.Move), choose, cancel }
    enum Kind { case down, up, flags }
    static func read(_ k: Kind, code: Int, command: Bool, shift: Bool, other: Bool, open: Bool) -> Action {
        if !open { return k == .down && code == 48 && command && !other ? .open(back: shift) : .pass }
        if k == .flags { return command ? .pass : .choose }
        guard k == .down else { return .swallow }
        switch code {
        case 48: return .move(shift ? .previous : .next)
        case 124: return .move(.next); case 123: return .move(.previous); case 125: return .move(.down); case 126: return .move(.up)
        case 36, 76: return .choose; case 53: return .cancel
        default: return .swallow
        }
    }
}
