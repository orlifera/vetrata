import ServiceManagement
import SwiftUI

struct PanelView: View {
    @State private var login = SMAppService.mainApp.status == .enabled
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            HStack { Text("Vetrata").font(.system(size: 20, weight: .semibold)); Spacer(); Toggle("Use Vetrata for Command-Tab", isOn: Binding(get: { store.state.on }, set: { v in store.update { $0.on = v } })).toggleStyle(.switch).labelsHidden() }
            TimelineView(.periodic(from: .now, by: 2)) { _ in
                VStack(alignment: .leading, spacing: 10) {
                    if AXIsProcessTrusted() { Text(store.state.on ? "Hold ⌘ and press Tab." : "Command-Tab works as usual.").foregroundStyle(.secondary) }
                    else { ask("To answer ⌘ Tab and switch windows, Vetrata needs Accessibility.", "Allow Accessibility") { _ = AXIsProcessTrustedWithOptions(["AXTrustedCheckOptionPrompt": true] as CFDictionary) } }
                    if !CGPreflightScreenCaptureAccess() { ask("To show previews and window titles, it needs Screen Recording.", "Allow Screen Recording") { CGRequestScreenCaptureAccess() } }
                }
            }
            Divider()
            VStack(alignment: .leading, spacing: 8) {
                Text("Project folders").font(.headline)
                Text("Every folder inside these is a project.").font(.callout).foregroundStyle(.secondary)
                ForEach(store.state.parents, id: \.self) { p in
                    HStack { Text((p as NSString).abbreviatingWithTildeInPath).lineLimit(1).truncationMode(.middle); Spacer(); Button("Remove", systemImage: "minus.circle") { store.update { $0.parents.removeAll { $0 == p } } }.labelStyle(.iconOnly).buttonStyle(.borderless) }
                }
                Button("Add folder…") {
                    let o = NSOpenPanel(); o.canChooseDirectories = true; o.canChooseFiles = false; o.prompt = "Add"; NSApp.activate()
                    if o.runModal() == .OK, let u = o.url { store.update { if !$0.parents.contains(u.path) { $0.parents.append(u.path) } } }
                }
            }
            Divider()
            Toggle("Open at login", isOn: Binding(get: { login }, set: { on in
                guard customData == nil else { return }
                try? on ? SMAppService.mainApp.register() : SMAppService.mainApp.unregister(); login = SMAppService.mainApp.status == .enabled
            })).toggleStyle(.checkbox)
            HStack { Spacer(); Button("Quit") { NSApp.terminate(nil) } }
        }.padding(20).frame(width: 310)
    }
    private func ask(_ why: String, _ button: String, _ go: @escaping () -> Void) -> some View { VStack(alignment: .leading, spacing: 6) { Text(why).fixedSize(horizontal: false, vertical: true); Button(button, action: go) } }
}
