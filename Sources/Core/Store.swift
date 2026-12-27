import Foundation
import Observation

/// Everything the app remembers: one JSON file in its own data folder.
@Observable final class Store {
    private(set) var state: AppState
    @ObservationIgnored let folder: URL
    @ObservationIgnored var onChange: [() -> Void] = []
    private var file: URL { folder.appendingPathComponent("state.json") }

    init(folder: URL) { self.folder = folder; state = Store.read(folder.appendingPathComponent("state.json")) ?? AppState() }
    private static func read(_ url: URL) -> AppState? {
        guard let d = try? Data(contentsOf: url) else { return nil }
        if let s = try? JSONDecoder().decode(AppState.self, from: d) { return s }
        let copy = url.appendingPathExtension("damaged")
        try? FileManager.default.removeItem(at: copy); try? FileManager.default.copyItem(at: url, to: copy)
        return nil
    }
    func update(_ change: (inout AppState) -> Void) {
        var s = state; change(&s); guard s != state else { return }
        state = s; save(); onChange.forEach { $0() }
    }
    private func save() {
        do {
            let e = JSONEncoder(); e.outputFormatting = [.prettyPrinted, .sortedKeys, .withoutEscapingSlashes]
            try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
            try e.encode(state).write(to: file, options: .atomic)
            try FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: file.path)
        } catch { NSLog("Vetrata could not save: %@", error.localizedDescription) }
    }
}
