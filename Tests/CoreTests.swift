import XCTest

final class CoreTests: XCTestCase {
    private func pane(_ n: UInt32, _ title: String, _ doc: String? = nil) -> Pane { Pane(window: n, pid: 1, app: "App", title: title, document: doc) }
    private let all = [Project(name: "shop-api", path: "/d/shop-api"), Project(name: "shop", path: "/d/shop"), Project(name: "go", path: "/d/go")]
    func testProject() {
        XCTAssertEqual(Projects.of(pane(1, "x", "/d/shop/a.swift"), among: all)?.name, "shop"); XCTAssertEqual(Projects.of(pane(1, "x", "/d/shop-api"), among: all)?.name, "shop-api")
        XCTAssertNil(Projects.of(pane(1, "x", "/d/shopping/a"), among: all)); XCTAssertEqual(Projects.of(pane(1, "about shop", "/d/go/a"), among: all)?.name, "go")
        XCTAssertEqual(Projects.of(pane(1, "main.ts — shop-api"), among: all)?.name, "shop-api"); XCTAssertEqual(Projects.of(pane(1, "me/Shop: issues"), among: all)?.name, "shop")
        XCTAssertNil(Projects.of(pane(1, "workshop, shops"), among: all)); XCTAssertNil(Projects.of(pane(1, "go home"), among: all)) // too short to trust in a title
        XCTAssertTrue(Projects.names("shop", in: "workshop shop"))
    }
    func testFind() throws {
        let d = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString); defer { try? FileManager.default.removeItem(at: d) }
        for n in ["shop", "shop-api", ".git"] { try FileManager.default.createDirectory(at: d.appendingPathComponent(n), withIntermediateDirectories: true) }; try Data().write(to: d.appendingPathComponent("notes.txt"))
        XCTAssertEqual(Projects.find(in: [d.path, "/nowhere"]).map(\.name), ["shop-api", "shop"]); XCTAssertEqual(Projects.find(in: [d.path])[1].path, d.path + "/shop")
    }
    func testGroups() {
        let g = Projects.group([pane(1, "mail"), pane(2, "shop"), pane(3, "shop-api"), pane(4, "a", "/d/shop/b")], all)
        XCTAssertEqual(g.map(\.name), ["shop", "shop-api", nil]); XCTAssertEqual(g[0].panes.map(\.window), [2, 4]); XCTAssertEqual(Projects.group([], all), [])
    }
    func testBoard() {
        let g = [Group(name: "a", panes: (1...3).map { pane($0, "") }), Group(name: "b", panes: (4...5).map { pane($0, "") }), Group(name: nil, panes: (6...12).map { pane($0, "") })]
        let r = Board.place(g, columns: 4); XCTAssertEqual(r.map { $0.map(\.panes.count) }, [[3], [2], [4], [3]]); XCTAssertEqual(Board.place(g, columns: 5).map { $0.map(\.panes.count) }, [[3, 2], [5], [2]])
        for (w, h) in [(1500.0, 900.0), (900, 500), (200, 200)] { let b = Board(g, width: w, height: h); XCTAssertEqual(b.order.map(\.window), (1...12).map { UInt32($0) }) }
        XCTAssertGreaterThan(Board(g, width: 3000, height: 1500).tile, Board(g, width: 1300, height: 700).tile)
        var b = Board(); b.rows = r; XCTAssertEqual(b.moved("w12", .next), "w1"); XCTAssertEqual(b.moved("w1", .previous), "w12"); XCTAssertEqual(b.moved("w3", .down), "w5"); XCTAssertEqual(b.moved("w1", .up), "w10"); XCTAssertEqual(b.moved("gone", .next), "w1"); XCTAssertNil(Board().moved(nil, .down))
    }
    func testKeys() {
        func k(_ kind: Keys.Kind, _ code: Int, cmd: Bool = true, shift: Bool = false, other: Bool = false, open: Bool) -> Keys.Action { Keys.read(kind, code: code, command: cmd, shift: shift, other: other, open: open) }
        XCTAssertEqual(k(.down, 48, open: false), .open(back: false)); XCTAssertEqual(k(.down, 48, shift: true, open: false), .open(back: true)); XCTAssertEqual(k(.down, 48, cmd: false, open: false), .pass); XCTAssertEqual(k(.down, 48, other: true, open: false), .pass)
        for c in 0..<128 where c != 48 { XCTAssertEqual(k(.down, c, open: false), .pass); XCTAssertEqual(k(.up, c, open: false), .pass) }
        XCTAssertEqual(k(.flags, 55, cmd: false, open: true), .choose); XCTAssertEqual(k(.flags, 56, shift: true, open: true), .pass); XCTAssertEqual(k(.down, 53, open: true), .cancel); XCTAssertEqual(k(.down, 12, open: true), .swallow); XCTAssertEqual(k(.down, 48, shift: true, open: true), .move(.previous))
    }
    func testStore() throws {
        let d = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString); defer { try? FileManager.default.removeItem(at: d) }
        Store(folder: d).update { $0.parents = ["/a"] }; XCTAssertEqual(Store(folder: d).state.parents, ["/a"]); XCTAssertTrue(Store(folder: d).state.on)
    }
    func testADamagedFileIsKept() throws {
        let d = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString); defer { try? FileManager.default.removeItem(at: d) }
        try FileManager.default.createDirectory(at: d, withIntermediateDirectories: true)
        let file = d.appendingPathComponent("state.json"); try Data("oops".utf8).write(to: file)
        let s = Store(folder: d); XCTAssertEqual(s.state, AppState())
        var told = 0; s.onChange.append { told += 1 }
        s.update { $0.on = false }; s.update { $0.on = false }; XCTAssertEqual(told, 1, "the same value again is not a change")
        XCTAssertEqual(try String(contentsOf: file.appendingPathExtension("damaged"), encoding: .utf8), "oops"); XCTAssertFalse(Store(folder: d).state.on)
        XCTAssertEqual(try FileManager.default.attributesOfItem(atPath: file.path)[.posixPermissions] as? Int, 0o600)
    }
    func testSettingsWithMissingKeysKeepTheirDefaults() throws {
        let s = try JSONDecoder().decode(AppState.self, from: Data(#"{"parents":["/a"]}"#.utf8)); XCTAssertTrue(s.on); XCTAssertEqual(s.parents, ["/a"])
    }
    func testAnEmptySettingsFileKeepsEveryDefault() throws { XCTAssertEqual(try JSONDecoder().decode(AppState.self, from: Data("{}".utf8)), AppState()) }
    func testAnAppWithoutWindowsHasItsOwnPlace() {
        let g = Projects.group([pane(1, "shop"), Pane(window: nil, pid: 1, app: "Notes", title: "")], all); var b = Board(); b.rows = Board.place(g, columns: 4)
        XCTAssertEqual(b.order.map(\.id), ["w1", "p1"], "process 1 is not window 1"); XCTAssertEqual(b.moved("w1", .next), "p1"); XCTAssertEqual(b.moved("p1", .next), "w1")
    }
}
