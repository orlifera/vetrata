import Foundation

struct AppState: Codable, Equatable {
    var on = true
    /// Folders whose subfolders are projects, such as ~/Developer.
    var parents: [String] = []
    init() {}
    init(from d: Decoder) throws { let c = try d.container(keyedBy: CodingKeys.self); on = try c.decodeIfPresent(Bool.self, forKey: .on) ?? true; parents = try c.decodeIfPresent([String].self, forKey: .parents) ?? [] }
}
