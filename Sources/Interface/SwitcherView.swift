import SwiftUI

struct SwitcherView: View {
    let switcher: Switcher
    var body: some View {
        let b = switcher.board
        VStack(spacing: Board.gap) {
            ForEach(Array(b.rows.enumerated()), id: \.offset) { _, row in
                HStack(alignment: .top, spacing: Board.gap) {
                    ForEach(Array(row.enumerated()), id: \.offset) { _, s in
                        VStack(alignment: .leading, spacing: 8) {
                            Text(s.name ?? "Everything else").font(.headline).foregroundStyle(s.name == nil ? Color.primary.opacity(0.8) : Color.primary).lineLimit(1).padding(.leading, 6)
                            HStack(spacing: Board.gap) { ForEach(s.panes) { tile($0, b.tile) } }
                        }
                    }
                }
            }
        }
        .padding(24).glassEffect(.regular, in: .rect(cornerRadius: 34)).padding(20)
    }
    private static func icon(_ p: Pane) -> NSImage {
        #if DEBUG
        if p.app.hasPrefix("/") { return NSWorkspace.shared.icon(forFile: p.app) } // the samples for the README
        #endif
        return NSRunningApplication(processIdentifier: p.pid)?.icon ?? NSImage()
    }
    private func tile(_ p: Pane, _ w: Double) -> some View {
        let on = switcher.chosen == p.id, icon = Self.icon(p)
        return VStack(spacing: 6) {
            ZStack {
                if let i = switcher.pictures[p.id] { Image(decorative: i, scale: 2).resizable().scaledToFit().clipShape(.rect(cornerRadius: 8)).shadow(color: .black.opacity(0.25), radius: 5, y: 2) }
                else { Image(nsImage: icon).resizable().scaledToFit().frame(width: w * 0.3) }
            }.frame(width: w, height: w * 0.625)
            HStack(spacing: 6) { Image(nsImage: icon).resizable().frame(width: 18, height: 18); Text(p.title).font(.callout).lineLimit(1).truncationMode(.middle) }.frame(maxWidth: w).frame(height: 20)
        }
        .padding(7).background(on ? AnyShapeStyle(.tint.opacity(0.35)) : AnyShapeStyle(.clear), in: .rect(cornerRadius: 16)).overlay { if on { RoundedRectangle(cornerRadius: 16).strokeBorder(.tint, lineWidth: 2.5) } }
        .contentShape(.rect).onTapGesture { switcher.choose(p.id) }.accessibilityElement(children: .ignore).accessibilityLabel("\(p.title), \(p.app)").accessibilityAddTraits(on ? [.isButton, .isSelected] : .isButton)
    }
}
